using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class DashboardApiTenantBoundaryTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Dashboard_endpoint_returns_the_requested_public_school_uuid_only()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());

        using var response = await client.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var content = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(content);
        var root = document.RootElement;
        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal(
            fixture.TenantASchoolUuid,
            root.GetProperty("data").GetProperty("school_uuid").GetGuid());
        Assert.DoesNotContain(
            root.GetProperty("data").EnumerateObject(),
            property => property.Name.EndsWith("_id", StringComparison.Ordinal));
    }
}
