using System.Net.Http.Json;
using System.Text.Json;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.Schedules.Entities;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Sections.Entities;
using ClassPilot.Api.Features.Subscriptions.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Tests.Integration;

[Collection("Scheduling integration")]
public sealed class SchedulingIntegrityApiTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Scope_preserves_group_bookings_and_input_changes_invalidate_drafts_and_results()
    {
        var fixture = TenantFixture.Load();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.ConnectionString).Options);
        var scenario = await SeedAsync(db, fixture.TenantBSchoolUuid);
        await using var factory = new ApiFactory(enableSchedulingWorker: true);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());

        var schoolPath = $"/api/v1/schools/{fixture.TenantBSchoolUuid}";
        var termPath = $"{schoolPath}/academic-terms/{scenario.Term.Uuid}";
        var snapshot = await SendAsync(await client.GetAsync($"{termPath}/scheduling-problem"));
        var firstPlacement = new
        {
            assignment_uuid = scenario.GroupAssignment.Uuid, meeting_index = 0,
            time_slot_uuid = scenario.Slots[0].Uuid, time_slot_uuids = new[] { scenario.Slots[0].Uuid },
            room_uuid = scenario.RoomUuid, is_locked = false
        };
        var otherPlacement = firstPlacement with
        {
            assignment_uuid = scenario.SectionAssignment.Uuid, time_slot_uuid = scenario.Slots[1].Uuid,
            time_slot_uuids = new[] { scenario.Slots[1].Uuid }
        };
        var draftRequest = new
        {
            idempotency_key = Guid.NewGuid(), expected_meeting_count = 2, seed = 2026,
            input_revision = snapshot.GetProperty("input_revision").GetInt64(),
            entries = new[] { firstPlacement, otherPlacement }
        };
        var baseline = await SendAsync(await client.PostAsJsonAsync($"{termPath}/browser-draft", draftRequest));
        var baselineUuid = baseline.GetProperty("version_uuid").GetGuid();
        var baselinePath = $"{schoolPath}/schedule-versions/{baselineUuid}";
        var legacyDraft = new ScheduleVersion
        {
            SchoolId = scenario.Term.SchoolId,
            AcademicTermId = scenario.Term.Id,
            VersionNumber = baseline.GetProperty("version_number").GetInt32() + 1,
            CreatedBy = fixture.TenantBUserId
        };
        db.ScheduleVersions.Add(legacyDraft);
        await db.SaveChangesAsync();

        var versions = await SendAsync(await client.GetAsync($"{termPath}/schedule-versions"));
        var legacy = Assert.Single(versions.EnumerateArray(),
            version => version.GetProperty("version_uuid").GetGuid() == legacyDraft.Uuid);
        Assert.True(legacy.GetProperty("inputs_stale").GetBoolean());
        Assert.True(legacy.GetProperty("inputs_unverified").GetBoolean());
        Assert.False(legacy.TryGetProperty("input_revision", out _));
        Assert.False(legacy.TryGetProperty("id", out _));
        var current = Assert.Single(versions.EnumerateArray(),
            version => version.GetProperty("version_uuid").GetGuid() == baselineUuid);
        Assert.False(current.GetProperty("inputs_stale").GetBoolean());
        Assert.False(current.GetProperty("inputs_unverified").GetBoolean());
        using var legacySubmission = await client.PostAsJsonAsync(
            $"{schoolPath}/schedule-versions/{legacyDraft.Uuid}/workflow",
            new { action = "submit_review", expected_revision = legacyDraft.Revision });
        Assert.Equal(HttpStatusCode.Conflict, legacySubmission.StatusCode);
        Assert.Contains("predates input tracking", await legacySubmission.Content.ReadAsStringAsync());

        var legacyPath = $"{schoolPath}/schedule-versions/{legacyDraft.Uuid}";
        var validateRequest = new { expected_revision = legacyDraft.Revision };
        using var failedValidation = await client.PostAsJsonAsync($"{legacyPath}/validate-draft", validateRequest);
        Assert.Equal(HttpStatusCode.BadRequest, failedValidation.StatusCode);
        await db.Entry(legacyDraft).ReloadAsync();
        Assert.Null(legacyDraft.InputRevision);
        Assert.Equal(validateRequest.expected_revision, legacyDraft.Revision);

        using var otherTenant = factory.CreateClient();
        otherTenant.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var forbiddenValidation = await otherTenant.PostAsJsonAsync($"{legacyPath}/validate-draft", validateRequest);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenValidation.StatusCode);

        var originalDraft = await db.ScheduleVersions.AsNoTracking().Include(version => version.Entries)
            .SingleAsync(version => version.Uuid == baselineUuid);
        var legacyEntries = originalDraft.Entries.Select(entry => new ScheduleEntry
        {
            SchoolId = legacyDraft.SchoolId, ScheduleVersionId = legacyDraft.Id,
            TeachingAssignmentId = entry.TeachingAssignmentId, RoomId = entry.RoomId,
            ScheduleTimeSlotId = entry.ScheduleTimeSlotId, MeetingIndex = entry.MeetingIndex,
            DayOfWeek = entry.DayOfWeek, StartsAtMinute = entry.StartsAtMinute,
            EndsAtMinute = entry.EndsAtMinute, IsLocked = entry.IsLocked
        }).ToArray();
        db.ScheduleEntries.AddRange(legacyEntries);
        await db.SaveChangesAsync();
        var legacyEntriesBefore = await SendAsync(await client.GetAsync($"{legacyPath}/entries"));
        var firstLegacyEntryId = legacyEntries[0].Id;
        await db.ScheduleResourceBookings.Where(booking => booking.ScheduleEntryId == firstLegacyEntryId
            && booking.ResourceKind == "room").ExecuteDeleteAsync();

        var validatedDraft = await SendAsync(await client.PostAsJsonAsync($"{legacyPath}/validate-draft", validateRequest));
        Assert.Equal(legacyDraft.Uuid, validatedDraft.GetProperty("version_uuid").GetGuid());
        Assert.Equal(validateRequest.expected_revision + 1, validatedDraft.GetProperty("revision").GetInt32());
        Assert.Equal("draft", validatedDraft.GetProperty("status").GetString());
        Assert.True(await db.ScheduleResourceBookings.AnyAsync(booking =>
            booking.ScheduleEntryId == firstLegacyEntryId && booking.ResourceKind == "room"));
        var legacyEntriesAfter = await SendAsync(await client.GetAsync($"{legacyPath}/entries"));
        Assert.Equal(legacyEntriesBefore.GetRawText(), legacyEntriesAfter.GetRawText());

        versions = await SendAsync(await client.GetAsync($"{termPath}/schedule-versions"));
        var verified = Assert.Single(versions.EnumerateArray(),
            version => version.GetProperty("version_uuid").GetGuid() == legacyDraft.Uuid);
        Assert.False(verified.GetProperty("inputs_stale").GetBoolean());
        Assert.False(verified.GetProperty("inputs_unverified").GetBoolean());

        var baselineEntries = await SendAsync(await client.GetAsync($"{baselinePath}/entries"));
        var groupEntry = Assert.Single(baselineEntries.EnumerateArray(),
            item => item.GetProperty("assignment_uuid").GetGuid() == scenario.GroupAssignment.Uuid);
        var otherEntry = Assert.Single(baselineEntries.EnumerateArray(),
            item => item.GetProperty("assignment_uuid").GetGuid() == scenario.SectionAssignment.Uuid);
        var groupEntryUuid = groupEntry.GetProperty("entry_uuid").GetGuid();

        var swapped = await SendAsync(await client.PostAsJsonAsync(
            $"{baselinePath}/entries/{groupEntryUuid}/swap",
            new { second_entry_uuid = otherEntry.GetProperty("entry_uuid").GetGuid(), expected_revision = 1 }));
        var sectionBookings = await db.ScheduleResourceBookings.AsNoTracking()
            .Where(item => item.ScheduleEntry.Uuid == groupEntryUuid && item.ResourceKind == "section")
            .ToArrayAsync();
        Assert.Equal(2, sectionBookings.Length);
        Assert.All(sectionBookings, booking => Assert.Equal(495, booking.MinuteRange.LowerBound));
        await SendAsync(await client.PostAsJsonAsync($"{baselinePath}/workflow",
            new { action = "submit_review", expected_revision = swapped.GetProperty("revision").GetInt32() }));
        var approved = await SendAsync(await client.PostAsJsonAsync($"{baselinePath}/workflow",
            new { action = "approve", expected_revision = 3 }));

        var jobsPath = $"{termPath}/generation-jobs";
        var enqueueRequest = new
        {
            idempotency_key = Guid.NewGuid(), seed = 42, time_limit_ms = 15_000,
            baseline_schedule_version_uuid = baselineUuid, regeneration_scope = "teacher",
            scope_resource_uuid = scenario.ScopeTeacherUuid, use_advanced_solver = true
        };
        using var denied = await client.PostAsJsonAsync(jobsPath, enqueueRequest);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        var now = DateTime.UtcNow;
        var subscription = new Subscription
        {
            SchoolId = scenario.Term.SchoolId,
            PlanId = await db.SubscriptionPlans.Where(item => item.Code == "enterprise").Select(item => item.Id).SingleAsync(),
            Status = "active", StartsAt = now, CurrentPeriodEndsAt = now.AddDays(1), CreatedAt = now
        };
        db.Add(subscription);
        await db.SaveChangesAsync();
        try
        {
            var job = await SendAsync(await client.PostAsJsonAsync(jobsPath, enqueueRequest));
            var jobUuid = job.GetProperty("job_uuid").GetGuid();
            var jobPath = $"{schoolPath}/generation-jobs/{jobUuid}";
            JsonElement stagedJob = default;
            for (var attempt = 0; attempt < 40; attempt++)
            {
                var jobs = await SendAsync(await client.GetAsync(jobsPath));
                stagedJob = Assert.Single(jobs.EnumerateArray(), item => item.GetProperty("job_uuid").GetGuid() == jobUuid);
                if (stagedJob.GetProperty("status").GetString() is not ("queued" or "leased")) break;
                await Task.Delay(100);
            }
            Assert.Equal("result_ready", stagedJob.GetProperty("status").GetString());

            var preview = await SendAsync(await client.GetAsync($"{jobPath}/preview"));
            var outsideScope = Assert.Single(preview.EnumerateArray(),
                item => item.GetProperty("assignment_uuid").GetGuid() == scenario.GroupAssignment.Uuid);
            Assert.Equal(scenario.Slots[1].Uuid, outsideScope.GetProperty("time_slot_uuid").GetGuid());
            Assert.False(outsideScope.GetProperty("is_locked").GetBoolean());

            scenario.Availability.EndsAtMinute = 570;
            await db.SaveChangesAsync();
            versions = await SendAsync(await client.GetAsync($"{termPath}/schedule-versions"));
            var changed = Assert.Single(versions.EnumerateArray(),
                version => version.GetProperty("version_uuid").GetGuid() == baselineUuid);
            Assert.True(changed.GetProperty("inputs_stale").GetBoolean());
            Assert.False(changed.GetProperty("inputs_unverified").GetBoolean());
            using var staleJob = await client.PostAsync($"{jobPath}/finalize", null);
            Assert.Equal(HttpStatusCode.Conflict, staleJob.StatusCode);
            using var staleBrowser = await client.PostAsJsonAsync($"{termPath}/browser-draft",
                draftRequest with { idempotency_key = Guid.NewGuid() });
            Assert.Equal(HttpStatusCode.Conflict, staleBrowser.StatusCode);
            using var stalePublish = await client.PostAsJsonAsync($"{baselinePath}/workflow",
                new { action = "publish", expected_revision = approved.GetProperty("revision").GetInt32() });
            Assert.Equal(HttpStatusCode.Conflict, stalePublish.StatusCode);
            using var cancel = await client.DeleteAsync(jobPath);
            Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        }
        finally
        {
            db.Remove(subscription);
            await db.SaveChangesAsync();
        }
    }

    private static async Task<Scenario> SeedAsync(AppDbContext db, Guid schoolUuid)
    {
        var schoolId = await db.Schools.Where(item => item.Uuid == schoolUuid).Select(item => item.Id).SingleAsync();
        var teachers = await db.Teachers.Where(item => item.SchoolId == schoolId && item.IsActive)
            .OrderBy(item => item.Uuid).Take(2).ToArrayAsync();
        var subjectId = await db.Subjects.Where(item => item.SchoolId == schoolId && item.Code == "MATH7")
            .Select(item => item.Id).SingleAsync();
        var roomUuid = await db.Rooms.Where(item => item.SchoolId == schoolId && item.Code == "ROOM-1")
            .Select(item => item.Uuid).SingleAsync();
        var year = new SchoolYear
        {
            SchoolId = schoolId, Name = "Synthetic integrity year", StartsOn = new DateOnly(2033, 6, 1),
            EndsOn = new DateOnly(2034, 3, 31)
        };
        var term = new AcademicTerm
        {
            SchoolId = schoolId, SchoolYear = year, Name = "Synthetic integrity term",
            Sequence = 1, StartsOn = year.StartsOn, EndsOn = year.EndsOn
        };
        var shift = new ScheduleShift
        {
            SchoolId = schoolId, AcademicTerm = term, Code = "INTEGRITY", Name = "Synthetic shift",
            StartsAtMinute = 450, EndsAtMinute = 585
        };
        db.Add(shift);
        await db.SaveChangesAsync();

        var group = new LearningGroup
        {
            SchoolId = schoolId, SchoolYearId = year.Id, AcademicTermId = term.Id, Code = "CROSS",
            Name = "Synthetic cross-section lesson", GroupType = "cross_section"
        };
        var gradeId = await db.GradeLevels.Where(item => item.SchoolId == schoolId && item.GradeNumber == 7)
            .Select(item => item.Id).SingleAsync();
        var sections = new[] { "A", "B" }.Select(code => new Section
        {
            SchoolId = schoolId, SchoolYearId = year.Id, Code = code, Name = $"Synthetic Section {code}",
            GradeLevelId = gradeId, StudentCount = 12
        }).ToArray();
        db.Add(group);
        db.AddRange(sections);
        await db.SaveChangesAsync();

        foreach (var section in sections)
        {
            db.Add(new LearningGroupSection
            {
                SchoolId = schoolId, SchoolYearId = year.Id, LearningGroupId = group.Id, SectionId = section.Id
            });
            db.Add(new SectionShiftAssignment
            {
                SchoolId = schoolId, SchoolYearId = year.Id, AcademicTermId = term.Id,
                SectionId = section.Id, ShiftId = shift.Id
            });
        }
        var slots = Enumerable.Range(0, 3).Select(index => new ScheduleTimeSlot
        {
            SchoolId = schoolId, AcademicTermId = term.Id, ShiftId = shift.Id, DayOfWeek = 1,
            Sequence = (short)(index + 1), Label = $"Synthetic period {index + 1}",
            StartsAtMinute = (short)(450 + index * 45), EndsAtMinute = (short)(495 + index * 45)
        }).ToArray();
        var availability = teachers.Select(teacher => new TeacherAvailabilityWindow
        {
            SchoolId = schoolId, AcademicTermId = term.Id, TeacherId = teacher.Id, DayOfWeek = 1,
            StartsAtMinute = 450, EndsAtMinute = 585
        }).ToArray();
        var groupAssignment = new TeachingAssignment
        {
            SchoolId = schoolId, SchoolYearId = year.Id, AcademicTermId = term.Id, SubjectId = subjectId,
            TeacherId = teachers[0].Id, LearningGroupId = group.Id, MeetingsPerWeek = 1, MeetingDurationMinutes = 45
        };
        var sectionAssignment = new TeachingAssignment
        {
            SchoolId = schoolId, SchoolYearId = year.Id, AcademicTermId = term.Id, SubjectId = subjectId,
            TeacherId = teachers[1].Id, SectionId = sections[1].Id, MeetingsPerWeek = 1, MeetingDurationMinutes = 45
        };
        db.AddRange(slots);
        db.AddRange(availability);
        db.AddRange(groupAssignment, sectionAssignment);
        await db.SaveChangesAsync();
        return new(term, groupAssignment, sectionAssignment, roomUuid, teachers[1].Uuid, availability[0], slots);
    }

    private static async Task<JsonElement> SendAsync(HttpResponseMessage response)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, body);
            using var document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("data").Clone();
        }
    }

    private sealed record Scenario(AcademicTerm Term, TeachingAssignment GroupAssignment,
        TeachingAssignment SectionAssignment, Guid RoomUuid, Guid ScopeTeacherUuid,
        TeacherAvailabilityWindow Availability, ScheduleTimeSlot[] Slots);
}
