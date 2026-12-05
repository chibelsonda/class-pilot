using FluentValidation;

namespace ClassPilot.Api.Features.TeacherPortal.Requests;

public sealed record SetTeacherAccountLinkRequest(Guid? MembershipUuid);

public sealed record SaveTeacherAvailabilityRequest(
    Guid AcademicTermUuid,
    short DayOfWeek,
    short StartsAtMinute,
    short EndsAtMinute,
    string AvailabilityType,
    string Note,
    Guid? AvailabilityUuid);

public sealed record SubmitTeacherAbsenceRequest(
    DateOnly AbsenceDate,
    string Category,
    string Reason);

public sealed class SetTeacherAccountLinkRequestValidator
    : AbstractValidator<SetTeacherAccountLinkRequest>
{
    public SetTeacherAccountLinkRequestValidator()
    {
        RuleFor(request => request.MembershipUuid)
            .Must(uuid => uuid is null || uuid != Guid.Empty)
            .WithMessage("Membership UUID must be a valid public identifier.");
    }
}

public sealed class SaveTeacherAvailabilityRequestValidator
    : AbstractValidator<SaveTeacherAvailabilityRequest>
{
    public SaveTeacherAvailabilityRequestValidator()
    {
        RuleFor(request => request.AcademicTermUuid).NotEmpty();
        RuleFor(request => request.DayOfWeek).InclusiveBetween((short)1, (short)6);
        RuleFor(request => request.StartsAtMinute).InclusiveBetween((short)0, (short)1439);
        RuleFor(request => request.EndsAtMinute).InclusiveBetween((short)1, (short)1440);
        RuleFor(request => request.EndsAtMinute)
            .GreaterThan(request => request.StartsAtMinute)
            .WithMessage("End time must be after the start time.");
        RuleFor(request => request.AvailabilityType)
            .Must(value => value is "available" or "unavailable" or "preferred")
            .WithMessage("Availability type must be available, unavailable, or preferred.");
        RuleFor(request => request.Note).MaximumLength(500);
        RuleFor(request => request.AvailabilityUuid)
            .Must(uuid => uuid is null || uuid != Guid.Empty)
            .WithMessage("Availability UUID must be a valid public identifier.");
    }
}

public sealed class SubmitTeacherAbsenceRequestValidator
    : AbstractValidator<SubmitTeacherAbsenceRequest>
{
    public SubmitTeacherAbsenceRequestValidator()
    {
        RuleFor(request => request.AbsenceDate).NotEmpty();
        RuleFor(request => request.Category)
            .Must(value => value is "sick" or "personal" or "official_business" or "emergency" or "other")
            .WithMessage("Absence category is invalid.");
        RuleFor(request => request.Reason).NotEmpty().MinimumLength(3).MaximumLength(500);
    }
}
