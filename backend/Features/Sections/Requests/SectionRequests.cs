using FluentValidation;

namespace ClassPilot.Api.Features.Sections.Requests;

public sealed record SaveSectionRequest(
    Guid SchoolYearUuid,
    string Code,
    string Name,
    short GradeLevel,
    int StudentCount);

public sealed class SaveSectionRequestValidator : AbstractValidator<SaveSectionRequest>
{
    public SaveSectionRequestValidator()
    {
        RuleFor(request => request.SchoolYearUuid).NotEmpty();
        RuleFor(request => request.Code).NotEmpty().MaximumLength(40);
        RuleFor(request => request.Name).NotEmpty().MaximumLength(150);
        RuleFor(request => request.GradeLevel).InclusiveBetween((short)7, (short)12);
        RuleFor(request => request.StudentCount).GreaterThanOrEqualTo(0).LessThanOrEqualTo(500);
    }
}
