using ClassPilot.Api.Data;
using ClassPilot.Api.Middleware;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Extensions;

public static class WebApplicationExtensions
{
    public static async Task<bool> TryMigrateDatabaseAsync(
        this WebApplication app,
        string[] args)
    {
        if (!string.Equals(args.FirstOrDefault(), "migrate-database", StringComparison.Ordinal))
        {
            return false;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
        return true;
    }

    public static WebApplication UseClassPilotApplication(this WebApplication app)
    {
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
        return app;
    }
}
