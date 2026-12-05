using System.Text.Json;

namespace ClassPilot.Api.Features.Platform.Responses;

public sealed record PlatformContextResponse(Guid AdministratorUuid, bool IsPlatformAdministrator);

public sealed record PlatformOverviewResponse(
    long ActiveSchoolCount,
    long SuspendedSchoolCount,
    long TrialingSubscriptionCount,
    long ActiveSubscriptionCount,
    long ReadOnlySubscriptionCount,
    long PendingBillingRequestCount);

public sealed record PlatformSchoolResponse(
    Guid SchoolUuid,
    string Name,
    string? SchoolCode,
    string Status,
    string? PlanName,
    string? SubscriptionStatus,
    DateTimeOffset? AccessEndsAt,
    long MemberCount,
    long TeacherCount,
    long SectionCount,
    long TotalCount);

public sealed record PlatformSchoolStatusResponse(Guid SchoolUuid, string Status);

public sealed record PlatformSubscriptionPlanResponse(
    Guid PlanUuid,
    string Code,
    string Name,
    string? Description,
    string Currency,
    long? MonthlyPriceMinor,
    long? AnnualPriceMinor,
    short TrialDays,
    bool IsActive,
    JsonElement Entitlements);

public sealed record PlatformPlanMutationResponse(Guid PlanUuid, string Code, string Name);

public sealed record PlatformBillingRequestResponse(
    Guid RequestUuid,
    Guid SchoolUuid,
    string SchoolName,
    Guid PlanUuid,
    string PlanName,
    string RequestedInterval,
    string Status,
    string? Notes,
    DateTimeOffset CreatedAt);

public sealed record PlatformBillingReviewResponse(
    Guid RequestUuid,
    string Status,
    Guid? SubscriptionUuid);

public sealed record PlatformAuditLogResponse(
    Guid AuditUuid,
    string Action,
    string ResourceType,
    Guid? ResourceUuid,
    Guid? SchoolUuid,
    string? SchoolName,
    JsonElement ChangeSummary,
    Guid CorrelationUuid,
    DateTimeOffset CreatedAt,
    long TotalCount);

public sealed record PlatformCurriculumReviewResponse(
    Guid SchoolUuid,
    string SchoolName,
    Guid CurriculumUuid,
    string CurriculumName,
    Guid VersionUuid,
    string VersionLabel,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    string VerificationStatus,
    string? PolicyReference,
    long RequirementCount,
    string? ReviewDecision,
    string? ReviewNotes,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset SubmittedAt);

public sealed record PlatformCurriculumReviewMutationResponse(
    Guid VersionUuid,
    string VerificationStatus,
    DateTimeOffset ReviewedAt);
