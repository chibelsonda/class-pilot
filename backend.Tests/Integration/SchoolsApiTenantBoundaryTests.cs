using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class SchoolsApiTenantBoundaryTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Schools_endpoint_returns_only_the_authenticated_tenant_context()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();
        using var tenantAClient = factory.CreateClient();
        using var tenantBClient = factory.CreateClient();
        tenantAClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        tenantBClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());

        using var tenantAResponse = await tenantAClient.GetAsync("/api/v1/schools");
        using var tenantBResponse = await tenantBClient.GetAsync("/api/v1/schools");
        Assert.Equal(HttpStatusCode.OK, tenantAResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tenantBResponse.StatusCode);

        var tenantASchoolUuids = await ReadSchoolUuidsAsync(tenantAResponse);
        var tenantBSchoolUuids = await ReadSchoolUuidsAsync(tenantBResponse);
        Assert.Equal([fixture.TenantASchoolUuid], tenantASchoolUuids);
        Assert.Equal([fixture.TenantBSchoolUuid], tenantBSchoolUuids);
    }

    private static async Task<IReadOnlyList<Guid>> ReadSchoolUuidsAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(content);
        Assert.True(document.RootElement.GetProperty("success").GetBoolean());

        return document.RootElement
            .GetProperty("data")
            .EnumerateArray()
            .Select(school => school.GetProperty("school_uuid").GetGuid())
            .ToArray();
    }

}
