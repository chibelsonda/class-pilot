using FluentValidation;

namespace ClassPilot.Api.Features.Subjects.Requests;

public sealed record SaveSubjectRequest(
    Guid? DepartmentUuid,
    string Code,
    string Name,
    string? RequiredRoomType,
    string Color);

public sealed class SaveSubjectRequestValidator : AbstractValidator<SaveSubjectRequest>
{
    public SaveSubjectRequestValidator()
    {
        RuleFor(request => request.Code).NotEmpty().MaximumLength(40);
        RuleFor(request => request.Name).NotEmpty().MaximumLength(150);
        RuleFor(request => request.RequiredRoomType).MaximumLength(100);
        RuleFor(request => request.Color)
            .Matches("^#[0-9A-Fa-f]{6}$")
            .WithMessage("Color must be a six-digit hexadecimal color.");
    }
}
