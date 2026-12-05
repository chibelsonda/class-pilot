using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class AcademicCatalogApiTenantBoundaryTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Catalog_endpoints_return_public_uuid_fields_for_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());

        var requests = new[]
        {
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/departments?page_size=25",
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/subjects?page_size=25",
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/sections?school_year_uuid=10000000-0000-4000-8000-000000000002&page_size=25",
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/rooms?page_size=25",
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teachers?page_size=25"
        };

        foreach (var request in requests)
        {
            using var response = await client.GetAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await AssertPublicPagedResponseAsync(response, fixture.TenantASchoolUuid);
        }
    }

    private static async Task AssertPublicPagedResponseAsync(
        HttpResponseMessage response,
        Guid expectedSchoolUuid)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(content);
        var root = document.RootElement;
        Assert.True(root.GetProperty("success").GetBoolean());
        var items = root.GetProperty("data").GetProperty("items").EnumerateArray().ToArray();
        Assert.NotEmpty(items);
        Assert.All(items, item =>
        {
            Assert.Equal(expectedSchoolUuid, item.GetProperty("school_uuid").GetGuid());
            Assert.DoesNotContain(
                item.EnumerateObject(),
                property => property.Name.EndsWith("_id", StringComparison.Ordinal));
        });
    }
}
