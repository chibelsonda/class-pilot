using System.Net.Http.Json;
using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class TeacherPortalApiFlowTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task A_linked_teacher_can_read_context_manage_availability_and_submit_an_absence()
    {
        var fixture = TenantFixture.Load();
        const string schoolUuid = "10000000-0000-4000-8000-000000000010";
        const string termUuid = "10000000-0000-4000-8000-000000000012";
        const string teacherUuid = "30000000-0000-4000-8000-000000000010";
        const string membershipUuid = "a0000000-0000-4000-8000-000000000002";
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        var portalPath = $"/api/v1/schools/{schoolUuid}/teacher-portal";

        using var contextResponse = await client.GetAsync($"{portalPath}/context");
        Assert.Equal(HttpStatusCode.OK, contextResponse.StatusCode);
        using var contextDocument = await ParseAsync(contextResponse);
        var contextData = contextDocument.RootElement.GetProperty("data");
        Assert.Equal(Guid.Parse(teacherUuid), contextData.GetProperty("teacher_uuid").GetGuid());
        Assert.False(contextData.TryGetProperty("id", out _));

        using var linkOptionsResponse = await client.GetAsync($"{portalPath}/account-links/{teacherUuid}");
        Assert.Equal(HttpStatusCode.OK, linkOptionsResponse.StatusCode);
        using var linkOptionsDocument = await ParseAsync(linkOptionsResponse);
        var linkOption = Assert.Single(
            linkOptionsDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("membership_uuid").GetGuid() == Guid.Parse(membershipUuid));
        Assert.False(linkOption.TryGetProperty("id", out _));

        using var linkResponse = await client.PutAsJsonAsync(
            $"{portalPath}/account-links/{teacherUuid}",
            new { membership_uuid = Guid.Parse(membershipUuid) });
        Assert.Equal(HttpStatusCode.OK, linkResponse.StatusCode);
        using var linkDocument = await ParseAsync(linkResponse);
        Assert.Equal(Guid.Parse(membershipUuid), linkDocument.RootElement.GetProperty("data").GetProperty("membership_uuid").GetGuid());

        using var availabilityResponse = await client.GetAsync(
            $"{portalPath}/availability?academic_term_uuid={termUuid}");
        Assert.Equal(HttpStatusCode.OK, availabilityResponse.StatusCode);
        using var availabilityDocument = await ParseAsync(availabilityResponse);
        Assert.NotEmpty(availabilityDocument.RootElement.GetProperty("data").EnumerateArray());

        using var saveAvailabilityResponse = await client.PutAsJsonAsync(
            $"{portalPath}/availability",
            new
            {
                academic_term_uuid = Guid.Parse(termUuid),
                day_of_week = 6,
                starts_at_minute = 600,
                ends_at_minute = 660,
                availability_type = "preferred",
                note = "Integration test window",
                availability_uuid = (Guid?)null
            });
        Assert.Equal(HttpStatusCode.OK, saveAvailabilityResponse.StatusCode);
        using var saveAvailabilityDocument = await ParseAsync(saveAvailabilityResponse);
        var availabilityUuid = saveAvailabilityDocument.RootElement.GetProperty("data").GetProperty("availability_uuid").GetGuid();
        Assert.NotEqual(Guid.Empty, availabilityUuid);

        using var savedAvailabilityResponse = await client.GetAsync(
            $"{portalPath}/availability?academic_term_uuid={termUuid}");
        using var savedAvailabilityDocument = await ParseAsync(savedAvailabilityResponse);
        Assert.Contains(
            savedAvailabilityDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("availability_uuid").GetGuid() == availabilityUuid);

        using var archiveAvailabilityResponse = await client.DeleteAsync(
            $"{portalPath}/availability/{availabilityUuid}");
        Assert.Equal(HttpStatusCode.OK, archiveAvailabilityResponse.StatusCode);
        using var archiveAvailabilityDocument = await ParseAsync(archiveAvailabilityResponse);
        Assert.Equal(availabilityUuid, archiveAvailabilityDocument.RootElement.GetProperty("data").GetProperty("availability_uuid").GetGuid());

        using var submitAbsenceResponse = await client.PostAsJsonAsync(
            $"{portalPath}/absences",
            new
            {
                absence_date = "2026-12-15",
                category = "personal",
                reason = "Integration test absence"
            });
        Assert.Equal(HttpStatusCode.OK, submitAbsenceResponse.StatusCode);
        using var submitAbsenceDocument = await ParseAsync(submitAbsenceResponse);
        var absenceData = submitAbsenceDocument.RootElement.GetProperty("data");
        var absenceUuid = absenceData.GetProperty("absence_uuid").GetGuid();
        Assert.Equal("pending", absenceData.GetProperty("status").GetString());

        using var absencesResponse = await client.GetAsync($"{portalPath}/absences");
        Assert.Equal(HttpStatusCode.OK, absencesResponse.StatusCode);
        using var absencesDocument = await ParseAsync(absencesResponse);
        var absence = Assert.Single(
            absencesDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("absence_uuid").GetGuid() == absenceUuid);
        Assert.False(absence.TryGetProperty("id", out _));

        using var cancelAbsenceResponse = await client.DeleteAsync($"{portalPath}/absences/{absenceUuid}");
        Assert.Equal(HttpStatusCode.OK, cancelAbsenceResponse.StatusCode);
        using var cancelAbsenceDocument = await ParseAsync(cancelAbsenceResponse);
        Assert.Equal("cancelled", cancelAbsenceDocument.RootElement.GetProperty("data").GetProperty("status").GetString());
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(content);
    }
}
