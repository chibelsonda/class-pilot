using FluentValidation;

namespace ClassPilot.Api.Features.Substitutions.Requests;

public sealed record ReviewTeacherAbsenceRequest(string Decision, string ReviewNote);

public sealed record SaveScheduleExceptionRequest(
    Guid EntryUuid,
    DateOnly OccurrenceDate,
    string ExceptionType,
    Guid? AbsenceUuid,
    Guid? SubstituteTeacherUuid,
    Guid? ReplacementRoomUuid,
    string Reason);

public sealed record ReviewScheduleExceptionRequest(string Decision, string ReviewNote);

public sealed class ReviewTeacherAbsenceRequestValidator
    : AbstractValidator<ReviewTeacherAbsenceRequest>
{
    public ReviewTeacherAbsenceRequestValidator()
    {
        RuleFor(request => request.Decision)
            .Must(value => value is "approved" or "rejected")
            .WithMessage("Decision must be approved or rejected.");
        RuleFor(request => request.ReviewNote).MaximumLength(500);
        RuleFor(request => request.ReviewNote)
            .NotEmpty()
            .MinimumLength(2)
            .When(request => request.Decision == "rejected")
            .WithMessage("Add a short reason when rejecting an absence.");
    }
}

public sealed class SaveScheduleExceptionRequestValidator
    : AbstractValidator<SaveScheduleExceptionRequest>
{
    public SaveScheduleExceptionRequestValidator()
    {
        RuleFor(request => request.EntryUuid).NotEmpty();
        RuleFor(request => request.OccurrenceDate).NotEmpty();
        RuleFor(request => request.ExceptionType)
            .Must(value => value is "substitution" or "room_change" or "cancellation")
            .WithMessage("Exception type is invalid.");
        RuleFor(request => request.Reason).NotEmpty().MinimumLength(3).MaximumLength(500);
        RuleFor(request => request.AbsenceUuid)
            .Must(uuid => uuid is null || uuid != Guid.Empty)
            .WithMessage("Absence UUID must be a valid public identifier.");
        RuleFor(request => request.SubstituteTeacherUuid)
            .Must(uuid => uuid is null || uuid != Guid.Empty)
            .WithMessage("Substitute teacher UUID must be a valid public identifier.");
        RuleFor(request => request.ReplacementRoomUuid)
            .Must(uuid => uuid is null || uuid != Guid.Empty)
            .WithMessage("Replacement room UUID must be a valid public identifier.");
        RuleFor(request => request.AbsenceUuid)
            .NotNull()
            .When(request => request.ExceptionType == "substitution")
            .WithMessage("Select the approved absence for a substitution.");
        RuleFor(request => request.SubstituteTeacherUuid)
            .NotNull()
            .When(request => request.ExceptionType == "substitution")
            .WithMessage("Select a substitute teacher.");
        RuleFor(request => request.ReplacementRoomUuid)
            .NotNull()
            .When(request => request.ExceptionType == "room_change")
            .WithMessage("Select a replacement room.");
    }
}

public sealed class ReviewScheduleExceptionRequestValidator
    : AbstractValidator<ReviewScheduleExceptionRequest>
{
    public ReviewScheduleExceptionRequestValidator()
    {
        RuleFor(request => request.Decision)
            .Must(value => value is "approved" or "rejected")
            .WithMessage("Decision must be approved or rejected.");
        RuleFor(request => request.ReviewNote).MaximumLength(500);
        RuleFor(request => request.ReviewNote)
            .NotEmpty()
            .MinimumLength(2)
            .When(request => request.Decision == "rejected")
            .WithMessage("Add a short reason when rejecting an exception.");
    }
}
