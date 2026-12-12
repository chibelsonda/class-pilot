using ClassPilot.Api.Data;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Features.Auth.Services;
using ClassPilot.Api.Features.AcademicPeriods.Services;
using ClassPilot.Api.Features.Dashboard.Services;
using ClassPilot.Api.Features.Departments.Services;
using ClassPilot.Api.Features.Rooms.Services;
using ClassPilot.Api.Features.Sections.Services;
using ClassPilot.Api.Features.Subjects.Services;
using ClassPilot.Api.Features.Schools.Services;
using ClassPilot.Api.Features.Platform.Services;
using ClassPilot.Api.Features.Members.Services;
using ClassPilot.Api.Features.Notifications.Services;
using ClassPilot.Api.Features.SchoolProfiles.Services;
using ClassPilot.Api.Features.AcademicConfiguration.Services;
using ClassPilot.Api.Features.SchedulingReadiness.Services;
using ClassPilot.Api.Features.SchedulingInputs.Services;
using ClassPilot.Api.Features.SchedulingPolicies.Services;
using ClassPilot.Api.Features.SchedulingJobs.Services;
using ClassPilot.Api.Features.Schedules.Services;
using ClassPilot.Api.Features.Subscriptions.Services;
using ClassPilot.Api.Features.Teachers.Services;
using ClassPilot.Api.Features.TeacherPortal.Services;
using ClassPilot.Api.Features.Substitutions.Services;
using ClassPilot.Api.Features.Imports.Services;
using ClassPilot.Api.Features.Media.Services;
using ClassPilot.Api.Settings;
using ClassPilot.Api.Common.Storage;
using ClassPilot.Api.Features.SchedulingJobs.Worker;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace ClassPilot.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddClassPilotServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);
        services.AddScoped<AuthService>();
        services.AddSingleton<PasswordResetRateLimiter>();
        services.AddHttpClient<ResendPasswordResetEmailSender>();
        services.AddOptions<PasswordResetOptions>()
            .Bind(configuration.GetSection(PasswordResetOptions.SectionName))
            .Validate(options => Uri.TryCreate(options.PublicOrigin, UriKind.Absolute, out var origin)
                && origin.Scheme is "http" or "https"
                && origin.AbsolutePath is "" or "/"
                && string.IsNullOrEmpty(origin.Query)
                && string.IsNullOrEmpty(origin.Fragment),
                "PasswordReset:PublicOrigin must be an absolute HTTP(S) origin without a query or fragment.")
            .Validate(options => options.TokenLifetimeMinutes is >= 30 and <= 60,
                "PasswordReset:TokenLifetimeMinutes must be between 30 and 60 minutes.")
            .Validate(options => options.MinimumResponseMilliseconds is >= 100 and <= 2_000,
                "PasswordReset:MinimumResponseMilliseconds must be between 100 and 2000 milliseconds.")
            .Validate(options => !options.Provider.Equals("Resend", StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(options.ResendApiKey)
                    && Uri.TryCreate(options.ResendApiUrl, UriKind.Absolute, out var resendUri)
                    && resendUri.Scheme == Uri.UriSchemeHttps
                    && !string.IsNullOrWhiteSpace(options.FromEmail)),
                "PasswordReset Resend settings are incomplete.")
            .Validate(options => !options.Provider.Equals("Smtp", StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(options.SmtpHost)
                    && options.SmtpPort is >= 1 and <= 65535
                    && !string.IsNullOrWhiteSpace(options.FromEmail)),
                "PasswordReset SMTP settings are incomplete.")
            .ValidateOnStart();
        services.AddScoped<DisabledPasswordResetEmailSender>();
        services.AddScoped<SmtpPasswordResetEmailSender>();
        services.AddScoped<IPasswordResetEmailSender>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<PasswordResetOptions>>().Value;
            if (options.Provider.Equals("Resend", StringComparison.OrdinalIgnoreCase))
            {
                return serviceProvider.GetRequiredService<ResendPasswordResetEmailSender>();
            }

            if (options.Provider.Equals("Smtp", StringComparison.OrdinalIgnoreCase))
            {
                return serviceProvider.GetRequiredService<SmtpPasswordResetEmailSender>();
            }

            return serviceProvider.GetRequiredService<DisabledPasswordResetEmailSender>();
        });
        services.AddScoped<IDatabaseSessionFactory, DatabaseSessionFactory>();
        services.AddScoped<DatabaseQueryExecutor>();
        services.AddScoped<DashboardService>();
        services.AddScoped<AcademicPeriodsService>();
        services.AddScoped<TenantDbAccess>();
        services.AddScoped<DepartmentsService>();
        services.AddScoped<SubjectsService>();
        services.AddScoped<SectionsService>();
        services.AddScoped<RoomsService>();
        services.AddScoped<SchoolsService>();
        services.AddScoped<SchedulingReadinessService>();
        services.AddScoped<SchedulingInputsService>();
        services.AddScoped<SchedulingPoliciesService>();
        services.AddScoped<SchedulingJobsService>();
        services.AddScoped<SchedulingSnapshotBuilder>();
        services.AddScoped<ScheduleDraftWriter>();
        services.AddScoped<SchedulingRevisions>();
        services.AddScoped<SchedulesService>();
        services.AddScoped<SubscriptionsService>();
        services.AddScoped<PlatformService>();
        services.AddScoped<MembersService>();
        services.AddScoped<NotificationsService>();
        services.AddScoped<SchoolProfilesService>();
        services.AddScoped<AcademicConfigurationService>();
        services.AddScoped<TeachersService>();
        services.AddScoped<TeacherPortalService>();
        services.AddScoped<SubstitutionsService>();
        services.AddScoped<ImportsService>();
        services.AddScoped<MediaService>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddHostedService<SchedulingJobWorker>();
        return services;
    }

    public static IServiceCollection AddClassPilotAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var issuer = configuration["Jwt:Issuer"] ?? "ClassPilot.Api";
        var audience = configuration["Jwt:Audience"] ?? "ClassPilot.Web";
        var signingKey = configuration["CLASSPILOT_JWT_SIGNING_KEY"]
            ?? configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey)
            && (environment.IsDevelopment() || environment.IsEnvironment("Testing")))
        {
            signingKey = "classpilot-development-signing-key-change-me-32-chars";
        }

        if (string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException(
                "CLASSPILOT_JWT_SIGNING_KEY must be configured outside development.");
        }

        services.AddOptions<Settings.JwtSettings>()
            .Configure(options =>
            {
                options.Issuer = issuer;
                options.Audience = audience;
                options.SigningKey = signingKey;
                options.AccessTokenMinutes = configuration.GetValue("Jwt:AccessTokenMinutes", 120);
                options.RefreshTokenDays = configuration.GetValue("Jwt:RefreshTokenDays", 30);
            })
            .Validate(
                options => options.AccessTokenMinutes is >= 5 and <= 120,
                "Jwt:AccessTokenMinutes must be between 5 and 120 minutes.")
            .Validate(
                options => options.RefreshTokenDays is >= 1 and <= 90,
                "Jwt:RefreshTokenDays must be between 1 and 90 days.")
            .ValidateOnStart();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.RequireHttpsMetadata = !environment.IsDevelopment();
                options.Audience = audience;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = "sub"
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var subject = context.Principal?.FindFirst("sub")?.Value;
                        var role = context.Principal?.FindFirst("role")?.Value;
                        if (!Guid.TryParse(subject, out _)
                            || !string.Equals(role, "authenticated", StringComparison.Ordinal))
                        {
                            context.Fail("The access token claims are invalid.");
                        }

                        return Task.CompletedTask;
                    }
                };
            });
        services.AddAuthorization();
        return services;
    }
}
