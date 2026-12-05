using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class PlatformApiFlowTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task A_non_platform_user_receives_an_explicit_null_platform_context()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());

        using var response = await client.GetAsync("/api/v1/platform/context");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await ParseAsync(response);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("data").ValueKind);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task A_platform_administrator_can_read_platform_context_and_operational_collections()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", "90000000-0000-4000-8000-000000000003");

        using var contextResponse = await client.GetAsync("/api/v1/platform/context");
        Assert.Equal(HttpStatusCode.OK, contextResponse.StatusCode);
        using var contextDocument = await ParseAsync(contextResponse);
        var contextData = contextDocument.RootElement.GetProperty("data");
        Assert.True(contextData.GetProperty("is_platform_administrator").GetBoolean());
        Assert.False(contextData.TryGetProperty("id", out _));

        using var overviewResponse = await client.GetAsync("/api/v1/platform/overview");
        Assert.Equal(HttpStatusCode.OK, overviewResponse.StatusCode);
        using var overviewDocument = await ParseAsync(overviewResponse);
        Assert.True(overviewDocument.RootElement.GetProperty("data").GetProperty("active_school_count").GetInt64() >= 2);

        using var schoolsResponse = await client.GetAsync("/api/v1/platform/schools?page=1&page_size=10");
        Assert.Equal(HttpStatusCode.OK, schoolsResponse.StatusCode);
        using var schoolsDocument = await ParseAsync(schoolsResponse);
        var schools = schoolsDocument.RootElement.GetProperty("data").EnumerateArray().ToArray();
        Assert.Contains(schools, school => school.GetProperty("school_uuid").GetGuid() == fixture.TenantASchoolUuid);
        Assert.Contains(schools, school => school.GetProperty("school_uuid").GetGuid() == fixture.TenantBSchoolUuid);
        Assert.DoesNotContain("\"id\"", schoolsDocument.RootElement.GetProperty("data").ToString(), StringComparison.Ordinal);

        using var plansResponse = await client.GetAsync("/api/v1/platform/subscription-plans");
        Assert.Equal(HttpStatusCode.OK, plansResponse.StatusCode);
        using var plansDocument = await ParseAsync(plansResponse);
        Assert.Equal(JsonValueKind.Array, plansDocument.RootElement.GetProperty("data").ValueKind);

        using var billingResponse = await client.GetAsync("/api/v1/platform/billing-requests?status=all&limit=10");
        Assert.Equal(HttpStatusCode.OK, billingResponse.StatusCode);
        using var billingDocument = await ParseAsync(billingResponse);
        Assert.Equal(JsonValueKind.Array, billingDocument.RootElement.GetProperty("data").ValueKind);

        using var auditResponse = await client.GetAsync("/api/v1/platform/audit-logs?page=1&page_size=10");
        Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);
        using var auditDocument = await ParseAsync(auditResponse);
        Assert.Equal(JsonValueKind.Array, auditDocument.RootElement.GetProperty("data").ValueKind);

        using var curriculumResponse = await client.GetAsync("/api/v1/platform/curriculum-reviews?status=all&limit=10");
        Assert.Equal(HttpStatusCode.OK, curriculumResponse.StatusCode);
        using var curriculumDocument = await ParseAsync(curriculumResponse);
        Assert.Equal(JsonValueKind.Array, curriculumDocument.RootElement.GetProperty("data").ValueKind);
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(content);
    }
}
