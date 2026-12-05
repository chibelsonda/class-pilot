using FluentValidation;
using ClassPilot.Api.Common.Constants;

namespace ClassPilot.Api.Features.AcademicConfiguration.Requests;

public sealed class SaveGradeLevelRequestValidator : AbstractValidator<SaveGradeLevelRequest>
{
    public SaveGradeLevelRequestValidator()
    {
        RuleFor(request => request.GradeNumber).InclusiveBetween((short)7, (short)12);
        RuleFor(request => request.Label).Length(2, 80);
        RuleFor(request => request.Stage)
            .Must(stage => stage is "junior_high" or "senior_high")
            .WithMessage("Stage is invalid.");
    }
}

public sealed class SaveCurriculumRequestValidator : AbstractValidator<SaveCurriculumRequest>
{
    public SaveCurriculumRequestValidator()
    {
        RuleFor(request => request.Name).Length(2, 150);
        RuleFor(request => request.Description).MaximumLength(1000);
        RuleFor(request => request.VersionLabel).Length(1, 80);
        RuleFor(request => request.VerificationStatus)
            .Must(status => status is "sample" or "unverified" or "pending_review")
            .WithMessage("Verification status is invalid.");
        RuleFor(request => request.PolicyReference).MaximumLength(250);
        RuleFor(request => request)
            .Must(request => request.EffectiveFrom is null || request.EffectiveTo is null
                || request.EffectiveFrom <= request.EffectiveTo)
            .WithMessage("Effective end must be on or after effective start.");
    }
}

public sealed class SaveCurriculumRequirementRequestValidator
    : AbstractValidator<SaveCurriculumRequirementRequest>
{
    public SaveCurriculumRequirementRequestValidator()
    {
        RuleFor(request => request.RequiredInstructionalMinutes).InclusiveBetween(1, 10000);
        RuleFor(request => request.MeetingsPerWeek).InclusiveBetween((short)1, (short)20);
        RuleFor(request => request.MeetingDurationMinutes)
            .InclusiveBetween(15, 240)
            .Must(SchedulingDurationRules.IsSupportedMeetingDuration)
            .WithMessage(SchedulingDurationRules.SupportedMeetingDurationMessage);
        RuleFor(request => request.ConsecutivePeriods).InclusiveBetween((short)1, (short)6);
        RuleFor(request => request.RequiredRoomType).MaximumLength(100);
    }
}

public sealed class SaveLearningGroupRequestValidator : AbstractValidator<SaveLearningGroupRequest>
{
    public SaveLearningGroupRequestValidator()
    {
        RuleFor(request => request.Name).Length(2, 150);
        RuleFor(request => request.Code).Length(1, 40);
        RuleFor(request => request.GroupType)
            .Must(type => type is "elective" or "subgroup" or "cross_section" or "combined")
            .WithMessage("Group type is invalid.");
        RuleFor(request => request.SectionUuids).NotEmpty();
    }
}
