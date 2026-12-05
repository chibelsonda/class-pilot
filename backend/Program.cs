using System.Text.Json;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Data;
using ClassPilot.Api.Extensions;
using ClassPilot.Api.Middleware;
using ClassPilot.Api.Settings;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

var storageRootPath = builder.Configuration["Storage:RootPath"] ?? "storage";
var dataProtectionPath = Path.Combine(storageRootPath, "dataprotection");
Directory.CreateDirectory(dataProtectionPath);
builder.Services
    .AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath))
    .SetApplicationName("ClassPilot.Api");

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
    });
builder.Services.Configure<ApiBehaviorOptions>(options =>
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

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.CustomSchemaIds(type => type.FullName!.Replace('+', '.'));
});

builder.Services.AddOptions<DatabaseOptions>()
    .Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<StorageOptions>()
    .Bind(builder.Configuration.GetSection(StorageOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.RootPath), "Storage:RootPath is required.")
    .Validate(options => options.MaxFileSizeBytes is >= 1 and <= 2 * 1024 * 1024,
        "Storage:MaxFileSizeBytes must be between 1 byte and 2 MB.")
    .ValidateOnStart();

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var configuration = builder.Configuration;
    var connectionString = configuration["CLASSPILOT_DATABASE_URL"]
        ?? configuration.GetConnectionString("ClassPilot")
        ?? throw new InvalidOperationException("A ClassPilot PostgreSQL connection string is required.");
    options.UseNpgsql(connectionString, npgsqlOptions =>
        npgsqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.GetName().Name));
});

builder.Services.AddSingleton<NpgsqlDataSource>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var connectionString = configuration["CLASSPILOT_DATABASE_URL"]
        ?? configuration.GetConnectionString("ClassPilot")
        ?? "Host=127.0.0.1;Port=5432;Database=class_scheduler;Username=classpilot_api;Password=configure-via-user-secrets;Timeout=5;Command Timeout=10";

    return new NpgsqlDataSourceBuilder(connectionString).Build();
});
builder.Services.AddClassPilotServices();
builder.Services.AddHealthChecks()
    .AddCheck<PostgresReadinessHealthCheck>("postgres", tags: ["ready"]);

builder.Services.AddClassPilotAuthentication(builder.Configuration, builder.Environment);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;

    foreach (var value in builder.Configuration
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

    foreach (var value in builder.Configuration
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

builder.Services.AddRateLimiter(options =>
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
    options.AddPolicy(RateLimitPolicies.ApiRead, context =>
        CreateRateLimitPartition(context, RateLimitPolicies.ApiRequestsPerMinute));
    options.AddPolicy(RateLimitPolicies.AuthLogin, context =>
        CreateRateLimitPartition(context, RateLimitPolicies.LoginAttemptsPerMinute));
    options.AddPolicy(RateLimitPolicies.AuthRegister, context =>
        CreateRateLimitPartition(context, RateLimitPolicies.RegistrationAttemptsPerMinute));
    options.AddPolicy(RateLimitPolicies.AuthRefresh, context =>
        CreateRateLimitPartition(context, RateLimitPolicies.RefreshAttemptsPerMinute));
    options.AddPolicy(RateLimitPolicies.AuthLogout, context =>
        CreateRateLimitPartition(context, RateLimitPolicies.LogoutRequestsPerMinute));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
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

var app = builder.Build();

if (args.FirstOrDefault() == "migrate-database")
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
    return;
}

app.UseForwardedHeaders();
app.UseRouting();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<ApiStatusCodeMiddleware>();
app.UseCors("ClassPilotApp");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

await app.RunAsync();

static RateLimitPartition<string> CreateRateLimitPartition(HttpContext context, int permitLimit)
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

public partial class Program;
