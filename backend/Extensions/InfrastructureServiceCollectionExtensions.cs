using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Data;
using ClassPilot.Api.Settings;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClassPilot.Api.Extensions;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddClassPilotInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddClassPilotDataProtection(configuration);
        services.AddClassPilotMvc();
        services.AddClassPilotOptions(configuration);
        services.AddClassPilotDatabase(configuration);
        services.AddHealthChecks()
            .AddCheck<PostgresReadinessHealthCheck>("postgres", tags: ["ready"]);
        services.AddClassPilotForwardedHeaders(configuration);
        services.AddClassPilotRateLimiting();
        services.AddClassPilotCors(configuration);
        return services;
    }

    private static IServiceCollection AddClassPilotDataProtection(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var storageRootPath = configuration["Storage:RootPath"] ?? "storage";
        var dataProtectionPath = Path.Combine(storageRootPath, "dataprotection");
        Directory.CreateDirectory(dataProtectionPath);

        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath))
            .SetApplicationName("ClassPilot.Api");
        return services;
    }

    private static IServiceCollection AddClassPilotMvc(this IServiceCollection services)
    {
        services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
                options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
            });
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(entry => entry.Value?.Errors.Count > 0)
                    .ToDictionary(
                        entry => string.IsNullOrEmpty(entry.Key)
                            ? entry.Key
                            : char.ToLowerInvariant(entry.Key[0]) + entry.Key[1..],
                        entry => entry.Value!.Errors
                            .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                                ? $"{entry.Key} is invalid."
                                : error.ErrorMessage)
                            .Distinct()
                            .ToArray());

                return new UnprocessableEntityObjectResult(
                    ApiResponse.Fail("The request payload is invalid.", errors));
            };
        });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.CustomSchemaIds(type => type.FullName!.Replace('+', '.'));
        });
        return services;
    }

    private static IServiceCollection AddClassPilotOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateOnStart();
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.RootPath), "Storage:RootPath is required.")
            .Validate(options => options.MaxFileSizeBytes is >= 1 and <= 2 * 1024 * 1024,
                "Storage:MaxFileSizeBytes must be between 1 byte and 2 MB.")
            .ValidateOnStart();
        return services;
    }

    private static IServiceCollection AddClassPilotDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            var connectionString = configuration["CLASSPILOT_DATABASE_URL"]
                ?? configuration.GetConnectionString("ClassPilot")
                ?? throw new InvalidOperationException(
                    "A ClassPilot PostgreSQL connection string is required.");
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.GetName().Name));
        });

        services.AddSingleton<NpgsqlDataSource>(_ =>
        {
            var connectionString = configuration["CLASSPILOT_DATABASE_URL"]
                ?? configuration.GetConnectionString("ClassPilot")
                ?? "Host=127.0.0.1;Port=5432;Database=class_scheduler;Username=classpilot_api;Password=configure-via-user-secrets;Timeout=5;Command Timeout=10";

            return new NpgsqlDataSourceBuilder(connectionString).Build();
        });
        return services;
    }

    private static IServiceCollection AddClassPilotForwardedHeaders(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;

            foreach (var value in configuration
                .GetSection("ForwardedHeaders:KnownNetworks")
                .Get<string[]>() ?? [])
            {
                var parts = value.Split('/', 2, StringSplitOptions.TrimEntries);
                if (parts.Length != 2
                    || !IPAddress.TryParse(parts[0], out var address)
                    || !int.TryParse(parts[1], out var prefixLength))
                {
                    throw new InvalidOperationException(
                        $"ForwardedHeaders:KnownNetworks contains an invalid network: '{value}'.");
                }

                options.KnownIPNetworks.Add(new System.Net.IPNetwork(address, prefixLength));
            }

            foreach (var value in configuration
                .GetSection("ForwardedHeaders:KnownProxies")
                .Get<string[]>() ?? [])
            {
                if (!IPAddress.TryParse(value, out var address))
                {
                    throw new InvalidOperationException(
                        $"ForwardedHeaders:KnownProxies contains an invalid address: '{value}'.");
                }

                options.KnownProxies.Add(address);
            }
        });
        return services;
    }

    private static IServiceCollection AddClassPilotRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                context.HttpContext.Response.ContentType = "application/json";
                await context.HttpContext.Response.WriteAsJsonAsync(
                    ApiResponse.Fail("Too many requests. Please wait a moment and try again."),
                    cancellationToken);
            };

            AddPolicy(options, RateLimitPolicies.ApiRead, RateLimitPolicies.ApiRequestsPerMinute);
            AddPolicy(options, RateLimitPolicies.AuthLogin, RateLimitPolicies.LoginAttemptsPerMinute);
            AddPolicy(options, RateLimitPolicies.AuthRegister, RateLimitPolicies.RegistrationAttemptsPerMinute);
            AddPolicy(options, RateLimitPolicies.AuthRefresh, RateLimitPolicies.RefreshAttemptsPerMinute);
            AddPolicy(options, RateLimitPolicies.AuthLogout, RateLimitPolicies.LogoutRequestsPerMinute);
            AddPolicy(options, RateLimitPolicies.AuthForgotPassword, RateLimitPolicies.ForgotPasswordAttemptsPerMinute);
            AddPolicy(options, RateLimitPolicies.AuthResetPassword, RateLimitPolicies.ResetPasswordAttemptsPerMinute);
        });
        return services;
    }

    private static void AddPolicy(
        RateLimiterOptions options,
        string policyName,
        int permitLimit) =>
        options.AddPolicy(policyName, context => CreateRateLimitPartition(context, permitLimit));

    private static RateLimitPartition<string> CreateRateLimitPartition(
        HttpContext context,
        int permitLimit)
    {
        var authenticatedUser = context.User.FindFirst("sub")?.Value;
        var remoteAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var partitionKey = string.IsNullOrWhiteSpace(authenticatedUser)
            ? $"ip:{remoteAddress}"
            : $"user:{authenticatedUser}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    }

    private static IServiceCollection AddClassPilotCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options =>
        {
            options.AddPolicy("ClassPilotApp", policy =>
            {
                if (allowedOrigins.Length > 0)
                {
                    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
                }
                else
                {
                    policy.SetIsOriginAllowed(_ => false);
                }
            });
        });
        return services;
    }
}
