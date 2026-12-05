using FluentValidation;

namespace ClassPilot.Api.Features.Teachers.Requests;

public sealed record SaveTeacherSpecializationsRequest(Guid[] SubjectUuids);

public sealed class SaveTeacherSpecializationsRequestValidator
    : AbstractValidator<SaveTeacherSpecializationsRequest>
{
    public SaveTeacherSpecializationsRequestValidator()
    {
        RuleFor(request => request.SubjectUuids)
            .NotEmpty()
            .Must(subjectUuids => subjectUuids.Distinct().Count() == subjectUuids.Length)
            .WithMessage("Selected subjects must be unique.");
        RuleForEach(request => request.SubjectUuids).NotEmpty();
    }
}
