using FluentValidation;

namespace ClassPilot.Api.Features.SchedulingJobs.Requests;

public sealed record EnqueueSchedulingJobRequest(
    Guid IdempotencyKey,
    int Seed,
    int TimeLimitMs,
    Guid? BaselineScheduleVersionUuid,
    string RegenerationScope,
    Guid? ScopeResourceUuid,
    bool UseAdvancedSolver = true);

public sealed class EnqueueSchedulingJobRequestValidator : AbstractValidator<EnqueueSchedulingJobRequest>
{
    private static readonly string[] Scopes = ["full", "teacher", "section"];

    public EnqueueSchedulingJobRequestValidator()
    {
        RuleFor(request => request.IdempotencyKey).NotEmpty();
        RuleFor(request => request.TimeLimitMs).InclusiveBetween(1_000, 300_000);
        RuleFor(request => request.RegenerationScope).Must(value => Scopes.Contains(value))
            .WithMessage("Regeneration scope is invalid.");
        RuleFor(request => request)
            .Must(request => request.RegenerationScope == "full"
                ? request.ScopeResourceUuid is null
                : request.BaselineScheduleVersionUuid is not null && request.ScopeResourceUuid is not null)
            .WithMessage("Partial regeneration requires a baseline version and scope resource; full regeneration cannot select a scope resource.");
        RuleFor(request => request)
            .Must(request => request.UseAdvancedSolver || (request.RegenerationScope == "full"
                && request.BaselineScheduleVersionUuid is null && request.TimeLimitMs <= 30_000))
            .WithMessage("Standard generation runs from scratch with a time limit of up to 30 seconds.");
    }
}

public sealed record GenerationPreviewQuery(int Page = 1, int PageSize = 50);

public sealed record SaveBrowserScheduleRequest(
    Guid IdempotencyKey,
    int ExpectedMeetingCount,
    int Seed,
    IReadOnlyList<BrowserScheduleEntryRequest> Entries,
    long? InputRevision);

public sealed record BrowserScheduleEntryRequest(
    Guid AssignmentUuid,
    short MeetingIndex,
    Guid TimeSlotUuid,
    IReadOnlyList<Guid> TimeSlotUuids,
    Guid RoomUuid,
    bool IsLocked);

public sealed class SaveBrowserScheduleRequestValidator : AbstractValidator<SaveBrowserScheduleRequest>
{
    public SaveBrowserScheduleRequestValidator()
    {
        RuleFor(request => request.IdempotencyKey).NotEmpty();
        RuleFor(request => request.ExpectedMeetingCount).InclusiveBetween(1, 10_000);
        RuleFor(request => request.Entries).NotEmpty();
        RuleFor(request => request.Entries)
            .Must((request, entries) => entries.Count == request.ExpectedMeetingCount)
            .WithMessage("Expected meeting count must match the submitted entries.");
        RuleForEach(request => request.Entries).SetValidator(new BrowserScheduleEntryRequestValidator());
    }
}

public sealed class BrowserScheduleEntryRequestValidator : AbstractValidator<BrowserScheduleEntryRequest>
{
    public BrowserScheduleEntryRequestValidator()
    {
        RuleFor(entry => entry.AssignmentUuid).NotEmpty();
        RuleFor(entry => entry.MeetingIndex).InclusiveBetween((short)0, (short)19);
        RuleFor(entry => entry.TimeSlotUuid).NotEmpty();
        RuleFor(entry => entry.TimeSlotUuids).NotEmpty().Must((entry, slots) =>
            slots.Count > 0 && slots[0] == entry.TimeSlotUuid)
            .WithMessage("The first time-slot UUID must match time_slot_uuid.");
        RuleFor(entry => entry.RoomUuid).NotEmpty();
    }
}

public sealed class GenerationPreviewQueryValidator : AbstractValidator<GenerationPreviewQuery>
{
    public GenerationPreviewQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}
