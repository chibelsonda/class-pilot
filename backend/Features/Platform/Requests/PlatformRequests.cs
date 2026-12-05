using System.Text.Json;

namespace ClassPilot.Api.Features.Platform.Requests;

public sealed record UpdatePlatformSchoolStatusRequest(string Status);

public sealed record ReviewPlatformBillingRequest(
    string Decision,
    DateTimeOffset? PeriodEndsAt,
    int GraceDays,
    string ExternalReference,
    string ReviewNotes);

public sealed record SavePlatformSubscriptionPlanRequest(
    Guid? PlanUuid,
    string Code,
    string Name,
    string? Description,
    string Currency,
    long MonthlyPriceMinor,
    long AnnualPriceMinor,
    int TrialDays,
    bool IsActive,
    JsonElement Entitlements);

public sealed record ReviewPlatformCurriculumRequest(string Decision, string ReviewNotes);
