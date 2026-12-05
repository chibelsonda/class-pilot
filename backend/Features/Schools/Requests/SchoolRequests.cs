using FluentValidation;

namespace ClassPilot.Api.Features.Schools.Requests;

public sealed record OnboardSchoolRequest(
    string Name,
    string? SchoolCode,
    string SchoolYearName,
    DateOnly SchoolYearStartsOn,
    DateOnly SchoolYearEndsOn,
    string TermName,
    DateOnly TermEndsOn,
    string Timezone = "Asia/Manila");

public sealed class OnboardSchoolRequestValidator : AbstractValidator<OnboardSchoolRequest>
{
    public OnboardSchoolRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().Length(2, 200);
        RuleFor(request => request.SchoolCode).MaximumLength(50);
        RuleFor(request => request.SchoolYearName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.SchoolYearEndsOn)
            .GreaterThan(request => request.SchoolYearStartsOn)
            .WithMessage("The school year end date must be after the start date.");
        RuleFor(request => request.TermName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.TermEndsOn)
            .GreaterThanOrEqualTo(request => request.SchoolYearStartsOn)
            .LessThanOrEqualTo(request => request.SchoolYearEndsOn)
            .WithMessage("The term end date must be inside the school year.");
        RuleFor(request => request.Timezone).NotEmpty().MaximumLength(100);
    }
}
