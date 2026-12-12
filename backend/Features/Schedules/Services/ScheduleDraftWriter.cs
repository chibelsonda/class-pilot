using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schedules.Entities;
using ClassPilot.Api.Features.SchedulingJobs.Entities;
using ClassPilot.Api.Features.SchedulingJobs.Worker;
using ClassPilot.Api.Features.Schools.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Schedules.Services;

public sealed class ScheduleDraftWriter(AppDbContext dbContext)
{
    internal async Task<ScheduleVersion> SaveAsync(
        AcademicTerm term, Guid actorUuid, SchedulingProblem problem,
        IReadOnlyList<SchedulingResultValidator.Placement> entries, string metadata,
        CancellationToken cancellationToken, ScheduleGenerationJob? job = null)
    {
        SchedulingRevisions.RequireCurrent(term, problem.InputRevision);
        IReadOnlyList<SchedulingResultValidator.ValidatedPlacement> validated;
        try
        {
            validated = SchedulingResultValidator.Validate(problem, entries, requireComplete: true);
        }
        catch (SchedulingContractException exception)
        {
            throw new AppException(exception.Message);
        }

        var assignments = await dbContext.TeachingAssignments.AsNoTracking()
            .Where(item => item.SchoolId == term.SchoolId && item.AcademicTermId == term.Id
                && item.IsActive && item.ArchivedAt == null)
            .ToDictionaryAsync(item => item.Uuid, item => item.Id, cancellationToken);
        var roomUuids = entries.Select(entry => entry.RoomUuid).Distinct().ToArray();
        var rooms = await dbContext.Rooms.AsNoTracking()
            .Where(item => item.SchoolId == term.SchoolId && item.IsActive && roomUuids.Contains(item.Uuid))
            .ToDictionaryAsync(item => item.Uuid, item => item.Id, cancellationToken);
        var slotUuids = entries.Select(entry => entry.TimeSlotUuid).Distinct().ToArray();
        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(item => item.SchoolId == term.SchoolId && item.AcademicTermId == term.Id
                && item.IsActive && item.ArchivedAt == null && slotUuids.Contains(item.Uuid))
            .ToDictionaryAsync(item => item.Uuid, item => item.Id, cancellationToken);
        var versionNumber = (await dbContext.ScheduleVersions.AsNoTracking()
            .Where(item => item.SchoolId == term.SchoolId && item.AcademicTermId == term.Id)
            .MaxAsync(item => (int?)item.VersionNumber, cancellationToken) ?? 0) + 1;
        var now = DateTime.UtcNow;
        var version = new ScheduleVersion
        {
            SchoolId = term.SchoolId,
            AcademicTermId = term.Id,
            VersionNumber = versionNumber,
            InputRevision = term.SchedulingInputRevision,
            Seed = problem.Seed,
            CreatedBy = actorUuid,
            GenerationMetadata = metadata,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var placement in validated)
        {
            var request = placement.Request;
            var candidate = placement.Candidate;
            if (!assignments.TryGetValue(request.AssignmentUuid, out var assignmentId)
                || !rooms.TryGetValue(request.RoomUuid, out var roomId)
                || !slots.TryGetValue(request.TimeSlotUuid, out var slotId))
            {
                throw new AppException("A placement is no longer available in this academic term.");
            }
            version.Entries.Add(new ScheduleEntry
            {
                SchoolId = term.SchoolId,
                ScheduleVersion = version,
                TeachingAssignmentId = assignmentId,
                RoomId = roomId,
                ScheduleTimeSlotId = slotId,
                MeetingIndex = checked((short)request.MeetingIndex),
                DayOfWeek = checked((short)candidate.Day),
                StartsAtMinute = checked((short)candidate.StartMinute),
                EndsAtMinute = checked((short)candidate.EndMinute),
                IsLocked = request.IsLocked,
                CreatedAt = now,
                UpdatedAt = now
            });
        }
        dbContext.ScheduleVersions.Add(version);
        if (job is not null)
        {
            job.Status = "completed";
            job.ScheduleVersion = version;
            job.ResultEntries = null;
            job.CompletedAt = now;
            job.UpdatedAt = now;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return version;
    }
}
