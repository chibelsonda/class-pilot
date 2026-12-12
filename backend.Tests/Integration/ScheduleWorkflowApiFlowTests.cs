using System.Net.Http.Json;
using System.Text.Json;
using ClassPilot.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Tests.Integration;

[Collection("Scheduling integration")]
public sealed class ScheduleWorkflowApiFlowTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task A_result_ready_job_can_be_finalized_edited_reviewed_and_published()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000012";
        var assignmentUuid = Guid.Parse("90000000-0000-4000-8000-000000000010");
        var firstSlotUuid = Guid.Parse("70000000-0000-4000-8000-000000000010");
        var secondSlotUuid = Guid.Parse("70000000-0000-4000-8000-000000000011");
        var editSlotUuid = Guid.Parse("70000000-0000-4000-8000-000000000012");
        var firstRoomUuid = Guid.Parse("50000000-0000-4000-8000-000000000010");
        var editRoomUuid = Guid.Parse("50000000-0000-4000-8000-000000000011");
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());

        var jobsPath = $"/api/v1/schools/{fixture.TenantBSchoolUuid}/academic-terms/{academicTermUuid}/generation-jobs";
        using var enqueueResponse = await client.PostAsJsonAsync(
            jobsPath,
            new
            {
                idempotency_key = Guid.NewGuid(),
                seed = 2026,
                time_limit_ms = 15_000,
                baseline_schedule_version_uuid = (Guid?)null,
                regeneration_scope = "full",
                use_advanced_solver = false,
                scope_resource_uuid = (Guid?)null
            });
        var enqueueBody = await enqueueResponse.Content.ReadAsStringAsync();
        Assert.True(enqueueResponse.IsSuccessStatusCode, enqueueBody);
        using var enqueueDocument = JsonDocument.Parse(enqueueBody);
        var jobUuid = enqueueDocument.RootElement.GetProperty("data").GetProperty("job_uuid").GetGuid();

        await MarkJobResultReadyAsync(
            fixture.ConnectionString,
            jobUuid,
            assignmentUuid,
            firstSlotUuid,
            secondSlotUuid,
            firstRoomUuid);

        using var finalizeResponse = await client.PostAsync(
            $"/api/v1/schools/{fixture.TenantBSchoolUuid}/generation-jobs/{jobUuid}/finalize",
            content: null);
        var finalizeBody = await finalizeResponse.Content.ReadAsStringAsync();
        Assert.True(finalizeResponse.IsSuccessStatusCode, finalizeBody);
        using var finalizeDocument = JsonDocument.Parse(finalizeBody);
        var finalizedData = finalizeDocument.RootElement.GetProperty("data");
        Assert.Equal("completed", finalizedData.GetProperty("status").GetString());
        var versionUuid = finalizedData.GetProperty("schedule_version_uuid").GetGuid();
        Assert.NotEqual(Guid.Empty, versionUuid);

        using var entriesResponse = await client.GetAsync(
            $"/api/v1/schools/{fixture.TenantBSchoolUuid}/schedule-versions/{versionUuid}/entries");
        Assert.Equal(HttpStatusCode.OK, entriesResponse.StatusCode);
        using var entriesDocument = await ParseAsync(entriesResponse);
        var entry = Assert.Single(entriesDocument.RootElement.GetProperty("data").EnumerateArray());
        var entryUuid = entry.GetProperty("entry_uuid").GetGuid();
        Assert.False(entry.TryGetProperty("id", out _));
        Assert.Equal(firstSlotUuid, entry.GetProperty("time_slot_uuid").GetGuid());

        using var optionsResponse = await client.GetAsync(
            $"/api/v1/schools/{fixture.TenantBSchoolUuid}/schedule-versions/{versionUuid}/entries/{entryUuid}/edit-options");
        Assert.Equal(HttpStatusCode.OK, optionsResponse.StatusCode);
        using var optionsDocument = await ParseAsync(optionsResponse);
        Assert.NotEmpty(optionsDocument.RootElement.GetProperty("data").GetProperty("time_slots").EnumerateArray());
        Assert.NotEmpty(optionsDocument.RootElement.GetProperty("data").GetProperty("rooms").EnumerateArray());
        Assert.DoesNotContain("\"id\"", optionsDocument.RootElement.GetProperty("data").ToString(), StringComparison.Ordinal);

        using var viewer = factory.CreateClient();
        viewer.DefaultRequestHeaders.Add("X-Test-User-Id", "90000000-0000-4000-8000-000000000004");
        using var scheduler = factory.CreateClient();
        scheduler.DefaultRequestHeaders.Add("X-Test-User-Id", "90000000-0000-4000-8000-000000000005");
        using var principal = factory.CreateClient();
        principal.DefaultRequestHeaders.Add("X-Test-User-Id", "90000000-0000-4000-8000-000000000006");

        var versionPath = $"/api/v1/schools/{fixture.TenantBSchoolUuid}/schedule-versions/{versionUuid}";
        using var blockedEdit = await viewer.PutAsJsonAsync($"{versionPath}/entries/{entryUuid}",
            new { expected_revision = 1, time_slot_uuid = editSlotUuid, room_uuid = editRoomUuid });
        Assert.Equal(HttpStatusCode.Forbidden, blockedEdit.StatusCode);
        using var blockedWorkflow = await viewer.PostAsJsonAsync($"{versionPath}/workflow",
            new { expected_revision = 1, action = "submit_review", comment = "" });
        Assert.Equal(HttpStatusCode.Forbidden, blockedWorkflow.StatusCode);
        using var blockedShift = await viewer.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantBSchoolUuid}/academic-terms/{academicTermUuid}/schedule-shifts",
            new { name = "Additional shift", code = "DENIED", starts_at_minute = 420, ends_at_minute = 570, section_uuids = new[] { Guid.Parse("40000000-0000-4000-8000-000000000010") } });
        Assert.Equal(HttpStatusCode.Forbidden, blockedShift.StatusCode);

        using var updateResponse = await scheduler.PutAsJsonAsync(
            $"{versionPath}/entries/{entryUuid}",
            new
            {
                expected_revision = 1,
                time_slot_uuid = editSlotUuid,
                room_uuid = editRoomUuid
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        using var updateDocument = await ParseAsync(updateResponse);
        Assert.Equal(2, updateDocument.RootElement.GetProperty("data").GetProperty("revision").GetInt32());
        await AssertRoomBookingAsync(fixture.ConnectionString, entryUuid, editRoomUuid);

        using var historyResponse = await client.GetAsync($"{versionPath}/edit-history");
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        using var historyDocument = await ParseAsync(historyResponse);
        var historyData = historyDocument.RootElement.GetProperty("data");
        Assert.True(historyData.GetProperty("can_undo").GetBoolean());
        Assert.Single(historyData.GetProperty("operations").EnumerateArray());

        using var undoResponse = await client.PostAsJsonAsync(
            $"{versionPath}/edit-history/undo",
            new { expected_revision = 2 });
        Assert.Equal(HttpStatusCode.OK, undoResponse.StatusCode);
        using var undoDocument = await ParseAsync(undoResponse);
        Assert.Equal(3, undoDocument.RootElement.GetProperty("data").GetProperty("revision").GetInt32());
        await AssertRoomBookingAsync(fixture.ConnectionString, entryUuid, firstRoomUuid);

        using var redoResponse = await client.PostAsJsonAsync(
            $"{versionPath}/edit-history/redo",
            new { expected_revision = 3 });
        Assert.Equal(HttpStatusCode.OK, redoResponse.StatusCode);
        using var redoDocument = await ParseAsync(redoResponse);
        Assert.Equal(4, redoDocument.RootElement.GetProperty("data").GetProperty("revision").GetInt32());
        await AssertRoomBookingAsync(fixture.ConnectionString, entryUuid, editRoomUuid);

        using var submitResponse = await scheduler.PostAsJsonAsync(
            $"{versionPath}/workflow",
            new { expected_revision = 4, action = "submit_review", comment = "Ready for review" });
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);
        using var submitDocument = await ParseAsync(submitResponse);
        Assert.Equal("under_review", submitDocument.RootElement.GetProperty("data").GetProperty("status").GetString());

        using var blockedApproval = await scheduler.PostAsJsonAsync($"{versionPath}/workflow",
            new { expected_revision = 5, action = "approve", comment = "" });
        Assert.Equal(HttpStatusCode.Forbidden, blockedApproval.StatusCode);

        using var approveResponse = await principal.PostAsJsonAsync(
            $"{versionPath}/workflow",
            new { expected_revision = 5, action = "approve", comment = "Approved by integration test" });
        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);
        using var approveDocument = await ParseAsync(approveResponse);
        Assert.Equal("approved", approveDocument.RootElement.GetProperty("data").GetProperty("status").GetString());

        using var publishResponse = await principal.PostAsJsonAsync(
            $"{versionPath}/workflow",
            new { expected_revision = 6, action = "publish", comment = "Published by integration test" });
        Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);
        using var publishDocument = await ParseAsync(publishResponse);
        var publishedData = publishDocument.RootElement.GetProperty("data");
        Assert.Equal("published", publishedData.GetProperty("status").GetString());
        Assert.Equal(7, publishedData.GetProperty("revision").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, publishedData.GetProperty("published_at").ValueKind);

        using var reviewsResponse = await client.GetAsync($"{versionPath}/reviews");
        Assert.Equal(HttpStatusCode.OK, reviewsResponse.StatusCode);
        using var reviewsDocument = await ParseAsync(reviewsResponse);
        var actions = reviewsDocument.RootElement.GetProperty("data")
            .EnumerateArray()
            .Select(item => item.GetProperty("action").GetString() ?? string.Empty)
            .ToArray();
        Assert.Equal(["submitted", "approved", "published"], actions);

        using var finalEntriesResponse = await client.GetAsync(
            $"/api/v1/schools/{fixture.TenantBSchoolUuid}/schedule-versions/{versionUuid}/entries");
        Assert.Equal(HttpStatusCode.OK, finalEntriesResponse.StatusCode);
        using var finalEntriesDocument = await ParseAsync(finalEntriesResponse);
        var finalEntry = Assert.Single(finalEntriesDocument.RootElement.GetProperty("data").EnumerateArray());
        Assert.Equal(editSlotUuid, finalEntry.GetProperty("time_slot_uuid").GetGuid());
        Assert.Equal(editRoomUuid, finalEntry.GetProperty("room_uuid").GetGuid());

    }

    private static async Task AssertRoomBookingAsync(string connectionString, Guid entryUuid, Guid roomUuid)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options;
        await using var dbContext = new AppDbContext(options);
        var booking = await dbContext.ScheduleResourceBookings
            .Include(item => item.ScheduleEntry)
            .SingleAsync(item => item.ResourceKind == "room" && item.ScheduleEntry.Uuid == entryUuid);
        var roomId = await dbContext.Rooms.Where(room => room.Uuid == roomUuid).Select(room => room.Id).SingleAsync();
        Assert.Equal(roomId, booking.ResourceId);
        Assert.Equal(booking.ScheduleEntry.StartsAtMinute, booking.MinuteRange.LowerBound);
        Assert.Equal(booking.ScheduleEntry.EndsAtMinute, booking.MinuteRange.UpperBound);
        Assert.True(booking.MinuteRange.LowerBoundIsInclusive);
        Assert.False(booking.MinuteRange.UpperBoundIsInclusive);
    }

    private static async Task MarkJobResultReadyAsync(
        string connectionString,
        Guid jobUuid,
        Guid assignmentUuid,
        Guid firstSlotUuid,
        Guid secondSlotUuid,
        Guid roomUuid)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        await using var dbContext = new AppDbContext(options);
        var job = await dbContext.ScheduleGenerationJobs
            .SingleAsync(item => item.Uuid == jobUuid);
        job.Status = "result_ready";
        job.ResultEntries = JsonSerializer.Serialize(new[]
        {
            new
            {
                assignment_uuid = assignmentUuid,
                meeting_index = 0,
                time_slot_uuid = firstSlotUuid,
                time_slot_uuids = new[] { firstSlotUuid, secondSlotUuid },
                room_uuid = roomUuid,
                is_locked = false
            }
        });
        job.ResultMetrics = "{}";
        job.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(content);
    }
}
