using FluentValidation;

namespace ClassPilot.Api.Features.SchedulingPolicies.Requests;

public sealed record SaveSchedulingPolicyRequest(
    string Name,
    string OptimizationPreset,
    short MaxConsecutivePeriods,
    short MinimizeTeacherGapsWeight,
    short MinimizeSectionGapsWeight,
    short DistributeSubjectsWeight,
    short MinimizeRoomTransfersWeight,
    short PreferredPeriodsWeight,
    short ReduceConsecutiveWeight,
    short DesignatedRoomsWeight,
    short BalanceEarlyLateWeight,
    short PreserveExistingWeight);

public sealed class SaveSchedulingPolicyRequestValidator : AbstractValidator<SaveSchedulingPolicyRequest>
{
    private static readonly string[] Presets =
    ["balanced", "teacher_friendly", "section_friendly", "room_efficient", "minimal_changes", "custom"];

    public SaveSchedulingPolicyRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MinimumLength(2).MaximumLength(120);
        RuleFor(request => request.OptimizationPreset).Must(value => Presets.Contains(value))
            .WithMessage("Optimization preset is invalid.");
        RuleFor(request => request.MaxConsecutivePeriods).InclusiveBetween((short)1, (short)12);
        RuleFor(request => request.MinimizeTeacherGapsWeight).InclusiveBetween((short)0, (short)100);
        RuleFor(request => request.MinimizeSectionGapsWeight).InclusiveBetween((short)0, (short)100);
        RuleFor(request => request.DistributeSubjectsWeight).InclusiveBetween((short)0, (short)100);
        RuleFor(request => request.MinimizeRoomTransfersWeight).InclusiveBetween((short)0, (short)100);
        RuleFor(request => request.PreferredPeriodsWeight).InclusiveBetween((short)0, (short)100);
        RuleFor(request => request.ReduceConsecutiveWeight).InclusiveBetween((short)0, (short)100);
        RuleFor(request => request.DesignatedRoomsWeight).InclusiveBetween((short)0, (short)100);
        RuleFor(request => request.BalanceEarlyLateWeight).InclusiveBetween((short)0, (short)100);
        RuleFor(request => request.PreserveExistingWeight).InclusiveBetween((short)0, (short)100);
    }
}
