using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClassPilot.Api.Tests.Integration;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly bool enableSchedulingWorker;

    public ApiFactory(bool enableSchedulingWorker = false)
    {
        this.enableSchedulingWorker = enableSchedulingWorker;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ClassPilot"] =
                    Environment.GetEnvironmentVariable("CLASSPILOT_TEST_CONNECTION_STRING")
                    ?? "Host=127.0.0.1;Port=5432;Database=classpilot_test;Username=classpilot_api;Password=not-used;Timeout=1",
                ["Scheduling:Worker:Enabled"] = enableSchedulingWorker.ToString(),
                ["Scheduling:Worker:PollSeconds"] = "1",
                ["PasswordReset:PublicOrigin"] = "http://localhost:5173"
            });
        });
        builder.ConfigureTestServices(services =>
        {
            services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName,
                    _ => { });
        });
    }
}
