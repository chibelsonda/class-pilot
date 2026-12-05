namespace ClassPilot.Api.Features.SchedulingPolicies.Responses;

public sealed record SchedulingPolicyResponse(
    Guid Uuid,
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
    short PreserveExistingWeight,
    bool IsTermActive,
    DateTimeOffset UpdatedAt);

public sealed record SchedulingPolicyMutationResponse(Guid Uuid);
