using FluentValidation;

namespace ClassPilot.Api.Features.SchoolProfiles.Requests;

public sealed class SaveSchoolProfileRequestValidator : AbstractValidator<SaveSchoolProfileRequest>
{
    public SaveSchoolProfileRequestValidator()
    {
        RuleFor(request => request.Name).Length(2, 200);
        RuleFor(request => request.SchoolCode).MaximumLength(50);
        RuleFor(request => request.SchoolType)
            .Must(type => type is "public_secondary" or "public_integrated" or "science_high_school"
                or "private" or "laboratory" or "other")
            .WithMessage("School type is invalid.");
        RuleFor(request => request.Region).MaximumLength(120);
        RuleFor(request => request.SchoolsDivision).MaximumLength(160);
        RuleFor(request => request.District).MaximumLength(160);
        RuleFor(request => request.Address).MaximumLength(500);
        RuleFor(request => request.SchoolHeadName).MaximumLength(200);
        RuleFor(request => request.ContactEmail)
            .EmailAddress()
            .When(request => !string.IsNullOrWhiteSpace(request.ContactEmail))
            .WithMessage("Contact email is invalid.");
        RuleFor(request => request.ContactPhone).MaximumLength(50);
        RuleFor(request => request.SupportedGradeLevels)
            .NotEmpty()
            .Must(levels => levels.Distinct().Count() == levels.Length)
            .WithMessage("Supported grade levels must be unique.");
        RuleForEach(request => request.SupportedGradeLevels)
            .InclusiveBetween((short)7, (short)12);
        RuleFor(request => request.Timezone).Equal("Asia/Manila");
    }
}
