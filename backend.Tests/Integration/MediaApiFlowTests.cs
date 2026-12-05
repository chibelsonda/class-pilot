using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class MediaApiFlowTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task School_logo_media_is_tenant_authorized_and_uuid_only()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var form = new MultipartFormDataContent();
        using var image = new ByteArrayContent(PngHeader());
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(image, "file", "school-logo.png");

        using var uploadResponse = await authorizedClient.PostAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/media/profile/logo",
            form);

        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        using var uploadDocument = await ParseAsync(uploadResponse);
        var uploadData = uploadDocument.RootElement.GetProperty("data");
        var assetUuid = uploadData.GetProperty("asset_uuid").GetGuid();
        Assert.DoesNotContain("id", uploadData.EnumerateObject().Select(property => property.Name));

        using var mediaResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/media/{assetUuid}");
        Assert.Equal(HttpStatusCode.OK, mediaResponse.StatusCode);
        Assert.Equal("image/png", mediaResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngHeader(), await mediaResponse.Content.ReadAsByteArrayAsync());

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/media/{assetUuid}");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);

        using var deleteResponse = await authorizedClient.DeleteAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/media/profile/logo");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var stream = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }

    private static byte[] PngHeader() =>
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A
    ];
}
