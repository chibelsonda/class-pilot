using System.Text.Json;
using ClassPilot.Api.Features.SchedulingJobs.Worker;

namespace ClassPilot.Api.Tests.Unit;

public sealed class SchedulingJobWorkerTests
{
    [Fact]
    public void Solves_a_complete_uuid_only_problem_deterministically()
    {
        var first = SchedulingSolver.Solve(CreateProblem(), CancellationToken.None);
        var second = SchedulingSolver.Solve(CreateProblem(), CancellationToken.None);

        Assert.Equal("feasible", first.Status);
        Assert.Equal(first.Entries.Select(item => item.AssignmentUuid), second.Entries.Select(item => item.AssignmentUuid));
        Assert.Equal(first.Entries.Select(item => item.MeetingIndex), second.Entries.Select(item => item.MeetingIndex));
        Assert.Equal(first.Entries.Select(item => item.RoomUuid), second.Entries.Select(item => item.RoomUuid));
        Assert.Equal(first.Entries.Select(item => item.TimeSlotUuid), second.Entries.Select(item => item.TimeSlotUuid));
        Assert.Equal(2, first.Entries.Count);
        SchedulingSolver.ValidateResult(CreateProblem(), SchedulingCandidates.Build(CreateProblem()).Meetings,
            SchedulingCandidates.Build(CreateProblem()).Candidates, first.Entries);
    }

    [Fact]
    public void Reports_infeasible_when_teacher_weekly_limit_cannot_fit_all_meetings()
    {
        var problem = CreateProblem();
        problem.Teachers[0] = new TeacherSnapshot
        {
            Uuid = problem.Teachers[0].Uuid,
            DisplayName = problem.Teachers[0].DisplayName,
            QualifiedSubjectUuids = problem.Teachers[0].QualifiedSubjectUuids,
            Availability = problem.Teachers[0].Availability,
            PreferredAvailability = problem.Teachers[0].PreferredAvailability,
            MaxDailyMinutes = problem.Teachers[0].MaxDailyMinutes,
            MaxWeeklyMinutes = 60
        };

        var result = SchedulingSolver.Solve(problem, CancellationToken.None);

        Assert.Equal("infeasible", result.Status);
        Assert.Empty(result.Entries);
    }

    [Fact]
    public void Rejects_internal_identifier_keys_at_the_worker_boundary()
    {
        const string invalid = "{\"schema_version\":1,\"id\":1}";

        Assert.Throws<SchedulingContractException>(() => SchedulingProblem.Parse(invalid));
    }

    [Fact]
    public void Rejects_non_quarter_hour_time_ranges_at_the_worker_boundary()
    {
        var problem = CreateProblem();
        problem.TimeSlots[0] = new TimeSlotSnapshot
        {
            Uuid = problem.TimeSlots[0].Uuid,
            ShiftUuid = problem.TimeSlots[0].ShiftUuid,
            Day = problem.TimeSlots[0].Day,
            StartMinute = 455,
            EndMinute = 510,
            IsInstructional = true
        };

        Assert.Throws<SchedulingContractException>(problem.Validate);
    }

    [Fact]
    public void Generated_result_contains_public_uuid_fields_only()
    {
        var result = SchedulingSolver.Solve(CreateProblem(), CancellationToken.None);
        var json = JsonSerializer.Serialize(result.Entries, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        });

        Assert.DoesNotContain("\"id\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("_id", json, StringComparison.OrdinalIgnoreCase);
    }

    private static SchedulingProblem CreateProblem()
    {
        var teacherUuid = Guid.Parse("10000000-0000-4000-8000-000000000001");
        var roomUuid = Guid.Parse("20000000-0000-4000-8000-000000000001");
        var subjectUuid = Guid.Parse("30000000-0000-4000-8000-000000000001");
        var sectionUuid = Guid.Parse("40000000-0000-4000-8000-000000000001");
        var assignmentUuid = Guid.Parse("50000000-0000-4000-8000-000000000001");
        var shiftUuid = Guid.Parse("60000000-0000-4000-8000-000000000001");
        var slots = Enumerable.Range(0, 2).Select(day => new TimeSlotSnapshot
        {
            Uuid = Guid.Parse($"80000000-0000-4000-8000-00000000000{day + 1}"),
            ShiftUuid = shiftUuid,
            Day = day + 1,
            StartMinute = 450,
            EndMinute = 510,
            IsInstructional = true
        }).ToList();
        var availability = Enumerable.Range(1, 2).Select(day => new AvailabilityWindow
        {
            Day = day,
            StartMinute = 450,
            EndMinute = 510
        }).ToList();
        return new SchedulingProblem
        {
            SchemaVersion = 1,
            SchoolUuid = Guid.Parse("00000000-0000-4000-8000-000000000001"),
            SchoolYearUuid = Guid.Parse("00000000-0000-4000-8000-000000000002"),
            AcademicTermUuid = Guid.Parse("00000000-0000-4000-8000-000000000003"),
            Seed = 2026,
            TimeLimitMs = 5_000,
            Policy = new SchedulingPolicy
            {
                OptimizationPreset = "balanced",
                MaxConsecutivePeriods = 2
            },
            Teachers =
            [
                new TeacherSnapshot
                {
                    Uuid = teacherUuid,
                    DisplayName = "Synthetic Teacher",
                    QualifiedSubjectUuids = [subjectUuid],
                    Availability = availability,
                    MaxDailyMinutes = 120,
                    MaxWeeklyMinutes = 240
                }
            ],
            Rooms =
            [
                new RoomSnapshot
                {
                    Uuid = roomUuid,
                    Name = "Room 1",
                    RoomType = "classroom",
                    Capacity = 40,
                    Availability = availability
                }
            ],
            TimeSlots = slots,
            Assignments =
            [
                new AssignmentSnapshot
                {
                    Uuid = assignmentUuid,
                    TeacherUuid = teacherUuid,
                    SubjectUuid = subjectUuid,
                    SubjectCode = "MATH-SYN",
                    SubjectName = "Synthetic Mathematics",
                    SectionUuid = sectionUuid,
                    SectionResourceUuids = [sectionUuid],
                    AllowedTimeSlotUuids = slots.Select(item => item.Uuid).ToList(),
                    SectionName = "Synthetic Section",
                    StudentCount = 30,
                    RequiredRoomType = "classroom",
                    MeetingsPerWeek = 2,
                    MeetingDurationMinutes = 60,
                    ConsecutivePeriods = 1
                }
            ]
        };
    }
}
