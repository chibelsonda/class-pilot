using FluentValidation;

namespace ClassPilot.Api.Features.Schedules.Requests;

public sealed record UpdateScheduleEntryRequest(int ExpectedRevision, Guid TimeSlotUuid, Guid RoomUuid);

public sealed class UpdateScheduleEntryRequestValidator : AbstractValidator<UpdateScheduleEntryRequest>
{
    public UpdateScheduleEntryRequestValidator()
    {
        RuleFor(request => request.ExpectedRevision).GreaterThanOrEqualTo(1);
        RuleFor(request => request.TimeSlotUuid).NotEmpty();
        RuleFor(request => request.RoomUuid).NotEmpty();
    }
}

public sealed record SwapScheduleEntriesRequest(int ExpectedRevision, Guid SecondEntryUuid);

public sealed class SwapScheduleEntriesRequestValidator : AbstractValidator<SwapScheduleEntriesRequest>
{
    public SwapScheduleEntriesRequestValidator()
    {
        RuleFor(request => request.ExpectedRevision).GreaterThanOrEqualTo(1);
        RuleFor(request => request.SecondEntryUuid).NotEmpty();
    }
}

public sealed record RestoreScheduleEditRequest(int ExpectedRevision);

public sealed class RestoreScheduleEditRequestValidator : AbstractValidator<RestoreScheduleEditRequest>
{
    public RestoreScheduleEditRequestValidator()
    {
        RuleFor(request => request.ExpectedRevision).GreaterThanOrEqualTo(1);
    }
}

public sealed record ValidateScheduleDraftRequest(int ExpectedRevision);

public sealed class ValidateScheduleDraftRequestValidator : AbstractValidator<ValidateScheduleDraftRequest>
{
    public ValidateScheduleDraftRequestValidator() =>
        RuleFor(request => request.ExpectedRevision).GreaterThanOrEqualTo(1);
}

public sealed record TransitionScheduleVersionRequest(
    int ExpectedRevision, string Action, string Comment = "");

public sealed class TransitionScheduleVersionRequestValidator
    : AbstractValidator<TransitionScheduleVersionRequest>
{
    private static readonly string[] Actions = ["submit_review", "approve", "request_changes", "publish"];

    public TransitionScheduleVersionRequestValidator()
    {
        RuleFor(request => request.ExpectedRevision).GreaterThanOrEqualTo(1);
        RuleFor(request => request.Action).Must(value => Actions.Contains(value))
            .WithMessage("Schedule workflow action is invalid.");
        RuleFor(request => request.Comment).MaximumLength(2_000);
        RuleFor(request => request)
            .Must(request => request.Action != "request_changes" || !string.IsNullOrWhiteSpace(request.Comment))
            .WithMessage("A change request requires a comment.");
    }
}
