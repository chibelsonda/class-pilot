using FluentValidation;

namespace ClassPilot.Api.Features.Imports.Requests;

public sealed record ImportSchoolDataRequest(
    Guid? SchoolYearUuid,
    string ResourceType,
    string FileName,
    IReadOnlyList<IReadOnlyDictionary<string, string>> Rows);

public sealed class ImportSchoolDataRequestValidator : AbstractValidator<ImportSchoolDataRequest>
{
    public ImportSchoolDataRequestValidator()
    {
        RuleFor(request => request.ResourceType)
            .Must(value => value is "departments" or "subjects" or "sections" or "rooms" or "teachers")
            .WithMessage("Import resource type is invalid.");
        RuleFor(request => request.FileName).NotEmpty().MaximumLength(250);
        RuleFor(request => request.Rows).NotEmpty().Must(rows => rows.Count <= 2000)
            .WithMessage("Imports must contain between 1 and 2,000 rows.");
        RuleFor(request => request.SchoolYearUuid)
            .NotNull()
            .When(request => request.ResourceType == "sections")
            .WithMessage("Section imports require a school year.");
    }
}
