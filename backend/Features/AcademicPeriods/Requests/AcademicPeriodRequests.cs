using FluentValidation;

namespace ClassPilot.Api.Features.AcademicPeriods.Requests;

public sealed record SaveSchoolYearRequest(
    string Name,
    DateOnly StartsOn,
    DateOnly EndsOn,
    bool IsActive);

public sealed record SaveAcademicTermRequest(
    Guid SchoolYearUuid,
    string Name,
    short Sequence,
    DateOnly StartsOn,
    DateOnly EndsOn,
    bool IsActive);

public sealed record ApplyDepedCalendarSetupRequest(
    DateOnly Term1EndsOn,
    DateOnly Term2EndsOn);

public sealed class SaveSchoolYearRequestValidator : AbstractValidator<SaveSchoolYearRequest>
{
    public SaveSchoolYearRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(request => request.EndsOn)
            .GreaterThanOrEqualTo(request => request.StartsOn)
            .WithMessage("End date must be on or after the start date.");
    }
}

public sealed class SaveAcademicTermRequestValidator : AbstractValidator<SaveAcademicTermRequest>
{
    public SaveAcademicTermRequestValidator()
    {
        RuleFor(request => request.SchoolYearUuid).NotEmpty();
        RuleFor(request => request.Name).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(request => request.Sequence).InclusiveBetween((short)1, (short)20);
        RuleFor(request => request.EndsOn)
            .GreaterThanOrEqualTo(request => request.StartsOn)
            .WithMessage("End date must be on or after the start date.");
    }
}

public sealed class ApplyDepedCalendarSetupRequestValidator
    : AbstractValidator<ApplyDepedCalendarSetupRequest>
{
    public ApplyDepedCalendarSetupRequestValidator()
    {
        RuleFor(request => request.Term2EndsOn)
            .GreaterThan(request => request.Term1EndsOn)
            .WithMessage("Term two must end after term one.");
    }
}
