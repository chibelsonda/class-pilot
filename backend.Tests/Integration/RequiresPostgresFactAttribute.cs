using Xunit;

namespace ClassPilot.Api.Tests.Integration;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequiresPostgresFactAttribute : FactAttribute
{
    public RequiresPostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable("CLASSPILOT_TEST_CONNECTION_STRING")))
        {
            Skip = "Set CLASSPILOT_TEST_CONNECTION_STRING to run PostgreSQL integration tests.";
        }
    }
}

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequiresSchoolsTenantFixtureFactAttribute : FactAttribute
{
    public RequiresSchoolsTenantFixtureFactAttribute()
    {
        TenantFixture.TryCreate(out _, out var reason);
        Skip = string.IsNullOrEmpty(reason) ? null : reason;
    }
}
