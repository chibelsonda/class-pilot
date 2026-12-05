using FluentValidation;

namespace ClassPilot.Api.Features.Departments.Requests;

public sealed record SaveDepartmentRequest(string Name, string? Code);

public sealed class SaveDepartmentRequestValidator : AbstractValidator<SaveDepartmentRequest>
{
    public SaveDepartmentRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(150);
        RuleFor(request => request.Code).MaximumLength(40);
    }
}
