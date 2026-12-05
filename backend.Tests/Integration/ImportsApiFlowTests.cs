using System.Net.Http.Json;
using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class ImportsApiFlowTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task An_invalid_import_is_recorded_with_row_errors_and_remains_tenant_scoped()
    {
        var fixture = TenantFixture.Load();
        const string schoolUuid = "10000000-0000-4000-8000-000000000010";
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        var importsPath = $"/api/v1/schools/{schoolUuid}/imports";

        using var importResponse = await client.PostAsJsonAsync(
            importsPath,
            new
            {
                school_year_uuid = (Guid?)null,
                resource_type = "rooms",
                file_name = "rooms-invalid.csv",
                rows = new[]
                {
                    new Dictionary<string, string>
                    {
                        ["code"] = "",
                        ["name"] = "X",
                        ["room_type"] = "",
                        ["capacity"] = "not-a-number"
                    }
                }
            });
        Assert.Equal(HttpStatusCode.OK, importResponse.StatusCode);
        using var importDocument = await ParseAsync(importResponse);
        var importData = importDocument.RootElement.GetProperty("data");
        var jobUuid = importData.GetProperty("job_uuid").GetGuid();
        Assert.Equal("failed", importData.GetProperty("status").GetString());
        Assert.Equal(1, importData.GetProperty("row_count").GetInt32());
        Assert.Equal(4, importData.GetProperty("error_count").GetInt32());
        Assert.False(importData.TryGetProperty("id", out _));

        using var errorsResponse = await client.GetAsync($"{importsPath}/{jobUuid}/errors");
        Assert.Equal(HttpStatusCode.OK, errorsResponse.StatusCode);
        using var errorsDocument = await ParseAsync(errorsResponse);
        var errors = errorsDocument.RootElement.GetProperty("data").EnumerateArray().ToArray();
        Assert.Equal(4, errors.Length);
        Assert.All(errors, error => Assert.Equal(2, error.GetProperty("row_number").GetInt32()));
        Assert.DoesNotContain("\"id\"", errorsDocument.RootElement.GetProperty("data").ToString(), StringComparison.Ordinal);

        using var jobsResponse = await client.GetAsync(importsPath);
        Assert.Equal(HttpStatusCode.OK, jobsResponse.StatusCode);
        using var jobsDocument = await ParseAsync(jobsResponse);
        Assert.Contains(
            jobsDocument.RootElement.GetProperty("data").EnumerateArray(),
            job => job.GetProperty("uuid").GetGuid() == jobUuid);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{schoolUuid}/imports");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(content);
    }
}
