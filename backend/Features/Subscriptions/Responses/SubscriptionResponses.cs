using System.Text.Json;

namespace ClassPilot.Api.Features.Subscriptions.Responses;

public sealed record SubscriptionPlanResponse(
    Guid PlanUuid, string Code, string Name, string? Description, string Currency,
    long? MonthlyPriceMinor, long? AnnualPriceMinor, short TrialDays, JsonElement Entitlements);

public sealed record SchoolSubscriptionResponse(
    Guid SchoolUuid, Guid SubscriptionUuid, Guid PlanUuid, string PlanCode, string PlanName,
    string Status, string BillingInterval, DateTimeOffset StartsAt, DateTimeOffset? TrialEndsAt,
    DateTimeOffset? CurrentPeriodEndsAt, DateTimeOffset? GraceEndsAt, string Currency,
    long? PriceMinor, bool IsWritable, JsonElement Entitlements, JsonElement Usage);

public sealed record BillingRequestResponse(
    Guid RequestUuid, Guid PlanUuid, string PlanName, string RequestedInterval, string Status,
    string? Notes, string? ReviewNotes, DateTimeOffset CreatedAt, DateTimeOffset? ReviewedAt);

public sealed record BillingRequestMutationResponse(Guid RequestUuid, string Status);
