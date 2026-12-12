using System.Net.Http.Json;
using System.Text.Json;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schedules.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Tests.Integration;

[Collection("Scheduling integration")]
public sealed class SubstitutionsApiFlowTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task An_approved_absence_can_be_resolved_to_a_reviewed_substitution_exception()
    {
        var fixture = TenantFixture.Load();
        const string termUuid = "10000000-0000-4000-8000-000000000012";
        const string substituteTeacherUuid = "30000000-0000-4000-8000-000000000011";
        const string occurrenceDate = "2026-12-14";
        const string absenceReason = "Integration substitution absence";
        const string exceptionReason = "Approved substitute assignment";
        await ResetScenarioAsync(fixture.ConnectionString, Guid.Parse(termUuid), absenceReason, exceptionReason);
        var entryUuid = await CreatePublishedEntryAsync(
            fixture.ConnectionString,
            fixture.TenantBUserId,
            Guid.Parse(termUuid));

        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        var schoolPath = $"/api/v1/schools/{fixture.TenantBSchoolUuid}";

        using var absenceResponse = await client.PostAsJsonAsync(
            $"{schoolPath}/teacher-portal/absences",
            new
            {
                absence_date = occurrenceDate,
                category = "personal",
                reason = absenceReason
            });
        var absenceBody = await absenceResponse.Content.ReadAsStringAsync();
        Assert.True(absenceResponse.IsSuccessStatusCode, absenceBody);
        using var absenceDocument = JsonDocument.Parse(absenceBody);
        var absenceData = absenceDocument.RootElement.GetProperty("data");
        var absenceUuid = absenceData.GetProperty("absence_uuid").GetGuid();
        Assert.Equal("pending", absenceData.GetProperty("status").GetString());

        using var absenceReviewResponse = await client.PutAsJsonAsync(
            $"{schoolPath}/substitutions/absences/{absenceUuid}/review",
            new { decision = "approved", review_note = "Approved for substitution" });
        Assert.Equal(HttpStatusCode.OK, absenceReviewResponse.StatusCode);
        using var absenceReviewDocument = await ParseAsync(absenceReviewResponse);
        Assert.Equal("approved", absenceReviewDocument.RootElement.GetProperty("data").GetProperty("status").GetString());

        using var entriesResponse = await client.GetAsync(
            $"{schoolPath}/substitutions/entries?occurrence_date={occurrenceDate}");
        Assert.Equal(HttpStatusCode.OK, entriesResponse.StatusCode);
        using var entriesDocument = await ParseAsync(entriesResponse);
        var entry = Assert.Single(
            entriesDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("entry_uuid").GetGuid() == entryUuid);
        Assert.Equal(absenceUuid, entry.GetProperty("approved_absence_uuid").GetGuid());
        Assert.False(entry.TryGetProperty("id", out _));

        using var recommendationsResponse = await client.GetAsync(
            $"{schoolPath}/substitutions/entries/{entryUuid}/recommendations?occurrence_date={occurrenceDate}");
        Assert.Equal(HttpStatusCode.OK, recommendationsResponse.StatusCode);
        using var recommendationsDocument = await ParseAsync(recommendationsResponse);
        var recommendation = Assert.Single(
            recommendationsDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("teacher_uuid").GetGuid() == Guid.Parse(substituteTeacherUuid));
        Assert.True(recommendation.GetProperty("projected_daily_minutes").GetInt32() > 0);
        Assert.False(recommendation.TryGetProperty("id", out _));

        using var saveExceptionResponse = await client.PostAsJsonAsync(
            $"{schoolPath}/substitutions/exceptions",
            new
            {
                entry_uuid = entryUuid,
                occurrence_date = occurrenceDate,
                exception_type = "substitution",
                absence_uuid = absenceUuid,
                substitute_teacher_uuid = Guid.Parse(substituteTeacherUuid),
                replacement_room_uuid = (Guid?)null,
                reason = exceptionReason
            });
        var saveExceptionBody = await saveExceptionResponse.Content.ReadAsStringAsync();
        Assert.True(saveExceptionResponse.IsSuccessStatusCode, saveExceptionBody);
        using var saveExceptionDocument = JsonDocument.Parse(saveExceptionBody);
        var exceptionData = saveExceptionDocument.RootElement.GetProperty("data");
        var exceptionUuid = exceptionData.GetProperty("exception_uuid").GetGuid();
        Assert.Equal("pending", exceptionData.GetProperty("status").GetString());

        using var exceptionReviewResponse = await client.PutAsJsonAsync(
            $"{schoolPath}/substitutions/exceptions/{exceptionUuid}/review",
            new { decision = "approved", review_note = "Approved by integration test" });
        var exceptionReviewBody = await exceptionReviewResponse.Content.ReadAsStringAsync();
        Assert.True(exceptionReviewResponse.IsSuccessStatusCode, exceptionReviewBody);
        using var exceptionReviewDocument = JsonDocument.Parse(exceptionReviewBody);
        Assert.Equal("approved", exceptionReviewDocument.RootElement.GetProperty("data").GetProperty("status").GetString());

        using var exceptionsResponse = await client.GetAsync($"{schoolPath}/substitutions/exceptions");
        Assert.Equal(HttpStatusCode.OK, exceptionsResponse.StatusCode);
        using var exceptionsDocument = await ParseAsync(exceptionsResponse);
        var exception = Assert.Single(
            exceptionsDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("exception_uuid").GetGuid() == exceptionUuid);
        Assert.Equal("approved", exception.GetProperty("status").GetString());
        Assert.Equal("Substitute Teacher", exception.GetProperty("substitute_teacher_name").GetString());
        Assert.False(exception.TryGetProperty("id", out _));

        using var finalEntriesResponse = await client.GetAsync(
            $"{schoolPath}/substitutions/entries?occurrence_date={occurrenceDate}");
        Assert.Equal(HttpStatusCode.OK, finalEntriesResponse.StatusCode);
        using var finalEntriesDocument = await ParseAsync(finalEntriesResponse);
        var finalEntry = Assert.Single(
            finalEntriesDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("entry_uuid").GetGuid() == entryUuid);
        Assert.Equal(exceptionUuid, finalEntry.GetProperty("open_exception_uuid").GetGuid());
        Assert.Equal("approved", finalEntry.GetProperty("open_exception_status").GetString());
    }

    private static async Task ResetScenarioAsync(
        string connectionString,
        Guid termUuid,
        string absenceReason,
        string exceptionReason)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        await using var dbContext = new AppDbContext(options);
        var term = await dbContext.AcademicTerms.SingleAsync(item => item.Uuid == termUuid);
        var exceptions = await dbContext.ScheduleExceptions
            .Where(item => item.SchoolId == term.SchoolId && item.Reason == exceptionReason)
            .ToListAsync();
        dbContext.ScheduleExceptions.RemoveRange(exceptions);
        var absences = await dbContext.TeacherAbsences
            .Where(item => item.SchoolId == term.SchoolId && item.AcademicTermId == term.Id && item.Reason == absenceReason)
            .ToListAsync();
        dbContext.TeacherAbsences.RemoveRange(absences);
        await dbContext.SaveChangesAsync();
    }

    private static async Task<Guid> CreatePublishedEntryAsync(
        string connectionString,
        Guid createdBy,
        Guid termUuid)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        await using var dbContext = new AppDbContext(options);
        var term = await dbContext.AcademicTerms.SingleAsync(item => item.Uuid == termUuid);
        var assignment = await dbContext.TeachingAssignments.SingleAsync(item => item.Uuid == Guid.Parse("90000000-0000-4000-8000-000000000010"));
        var room = await dbContext.Rooms.SingleAsync(item => item.Uuid == Guid.Parse("50000000-0000-4000-8000-000000000010"));
        var slot = await dbContext.ScheduleTimeSlots.SingleAsync(item => item.Uuid == Guid.Parse("70000000-0000-4000-8000-000000000010"));
        var schoolId = term.SchoolId;
        var versionNumber = (await dbContext.ScheduleVersions
            .Where(item => item.AcademicTermId == term.Id)
            .MaxAsync(item => (int?)item.VersionNumber) ?? 0) + 1;
        var now = DateTime.UtcNow;
        var version = new ScheduleVersion
        {
            SchoolId = schoolId,
            AcademicTermId = term.Id,
            VersionNumber = versionNumber,
            Status = "draft",
            Revision = 1,
            GenerationMetadata = "{}",
            CreatedBy = createdBy,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.ScheduleVersions.Add(version);
        await dbContext.SaveChangesAsync();

        var entry = new ScheduleEntry
        {
            SchoolId = schoolId,
            ScheduleVersionId = version.Id,
            TeachingAssignmentId = assignment.Id,
            RoomId = room.Id,
            ScheduleTimeSlotId = slot.Id,
            MeetingIndex = 0,
            DayOfWeek = slot.DayOfWeek,
            StartsAtMinute = slot.StartsAtMinute,
            EndsAtMinute = slot.EndsAtMinute,
            IsLocked = false,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.ScheduleEntries.Add(entry);
        await dbContext.SaveChangesAsync();
        version.Status = "published";
        version.PublishedAt = now;
        await dbContext.SaveChangesAsync();
        return entry.Uuid;
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(content);
    }
}
