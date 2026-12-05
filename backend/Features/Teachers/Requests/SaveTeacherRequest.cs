using FluentValidation;

namespace ClassPilot.Api.Features.Teachers.Requests;

public sealed record SaveTeacherRequest(
    Guid? DepartmentUuid,
    string? EmployeeNumber,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Email);

public sealed class SaveTeacherRequestValidator : AbstractValidator<SaveTeacherRequest>
{
    public SaveTeacherRequestValidator()
    {
        RuleFor(request => request.EmployeeNumber).MaximumLength(50);
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.MiddleName).MaximumLength(100);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Email)
            .EmailAddress()
            .When(request => !string.IsNullOrWhiteSpace(request.Email));
    }
}
