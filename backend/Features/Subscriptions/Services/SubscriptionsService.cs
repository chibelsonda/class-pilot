using System.Net;
using System.Text.Json;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Subscriptions.Entities;
using ClassPilot.Api.Features.Subscriptions.Requests;
using ClassPilot.Api.Features.Subscriptions.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Subscriptions.Services;

public sealed class SubscriptionsService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<IReadOnlyList<SubscriptionPlanResponse>> ListPlansAsync(
        AuthenticatedUser user,
        CancellationToken cancellationToken)
    {
        await RequireUserIdAsync(user, cancellationToken);
        var plans = await dbContext.SubscriptionPlans
            .AsNoTracking()
            .Where(plan => plan.IsActive)
            .Include(plan => plan.Entitlements)
            .OrderBy(plan => plan.SortOrder)
            .ThenBy(plan => plan.Name)
            .ToListAsync(cancellationToken);
        return plans.Select(plan => new SubscriptionPlanResponse(
            plan.Uuid,
            plan.Code,
            plan.Name,
            plan.Description,
            plan.Currency,
            plan.MonthlyPriceMinor,
            plan.AnnualPriceMinor,
            plan.TrialDays,
            ToEntitlementJson(plan.Entitlements))).ToArray();
    }

    public async Task<SchoolSubscriptionResponse> GetSchoolSubscriptionAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var subscription = await GetSubscriptionAsync(schoolId, cancellationToken)
            ?? throw new AppException("The school subscription was not found.", HttpStatusCode.NotFound);

        var now = DateTime.UtcNow;
        var usage = await GetUsageAsync(schoolId, cancellationToken);
        return new SchoolSubscriptionResponse(
            schoolUuid,
            subscription.Uuid,
            subscription.Plan.Uuid,
            subscription.Plan.Code,
            subscription.Plan.Name,
            EffectiveStatus(subscription, now),
            subscription.BillingInterval,
            ToDateTimeOffset(subscription.StartsAt),
            ToNullableDateTimeOffset(subscription.TrialEndsAt),
            ToNullableDateTimeOffset(subscription.CurrentPeriodEndsAt),
            ToNullableDateTimeOffset(subscription.GraceEndsAt),
            subscription.Plan.Currency,
            subscription.BillingInterval == "annual"
                ? subscription.Plan.AnnualPriceMinor
                : subscription.Plan.MonthlyPriceMinor,
            IsWritable(subscription, now),
            ToEffectiveEntitlementJson(subscription.Plan.Entitlements, subscription.Entitlements),
            usage);
    }

    internal async Task RequireAdvancedSolverAsync(long schoolId, CancellationToken cancellationToken)
    {
        var subscription = await GetSubscriptionAsync(schoolId, cancellationToken);
        if (subscription is null || !IsWritable(subscription, DateTime.UtcNow)
            || !subscription.Plan.Entitlements.Any(plan => plan.EntitlementKey == "advanced_solver"
                && (subscription.Entitlements.SingleOrDefault(item => item.EntitlementKey == plan.EntitlementKey)?.Enabled
                    ?? plan.Enabled)))
            throw new AppException("The school needs a writable subscription with advanced generation enabled.",
                HttpStatusCode.Forbidden);
    }

    private Task<Subscription?> GetSubscriptionAsync(long schoolId, CancellationToken cancellationToken) =>
        dbContext.Subscriptions.AsNoTracking()
            .Include(item => item.Plan).ThenInclude(plan => plan.Entitlements)
            .Include(item => item.Entitlements)
            .Where(item => item.SchoolId == schoolId)
            .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<BillingRequestResponse>> ListBillingRequestsAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var requests = await dbContext.BillingRequests
            .AsNoTracking()
            .Include(request => request.RequestedPlan)
            .Where(request => request.SchoolId == schoolId)
            .OrderByDescending(request => request.CreatedAt)
            .ThenBy(request => request.Uuid)
            .ToListAsync(cancellationToken);
        return requests.Select(request => new BillingRequestResponse(
            request.Uuid,
            request.RequestedPlan.Uuid,
            request.RequestedPlan.Name,
            request.RequestedInterval,
            request.Status,
            request.Notes,
            request.ReviewNotes,
            ToDateTimeOffset(request.CreatedAt),
            ToNullableDateTimeOffset(request.ReviewedAt))).ToArray();
    }

    public async Task<BillingRequestMutationResponse> RequestChangeAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        RequestSubscriptionChangeRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await RequireAdministratorAsync(user, schoolUuid, cancellationToken);
        var plan = await dbContext.SubscriptionPlans
            .SingleOrDefaultAsync(candidate => candidate.Uuid == request.PlanUuid && candidate.IsActive, cancellationToken)
            ?? throw new AppException("Subscription plan is unavailable.", HttpStatusCode.BadRequest);
        if (await dbContext.BillingRequests.AnyAsync(candidate =>
            candidate.SchoolId == schoolId && candidate.Status == "pending", cancellationToken))
        {
            throw new AppException("Cancel the pending billing request before creating another.", HttpStatusCode.Conflict);
        }

        var userId = await RequireUserIdAsync(user, cancellationToken);
        var billingRequest = new BillingRequest
        {
            SchoolId = schoolId,
            RequestedPlanId = plan.Id,
            RequestedInterval = request.BillingInterval,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            RequestedByUserId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        dbContext.BillingRequests.Add(billingRequest);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new BillingRequestMutationResponse(billingRequest.Uuid, billingRequest.Status);
    }

    public async Task<BillingRequestMutationResponse> CancelRequestAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid requestUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await RequireAdministratorAsync(user, schoolUuid, cancellationToken);
        var billingRequest = await dbContext.BillingRequests
            .SingleOrDefaultAsync(request => request.SchoolId == schoolId
                && request.Uuid == requestUuid
                && request.Status == "pending", cancellationToken)
            ?? throw new AppException("Pending billing request was not found.", HttpStatusCode.NotFound);
        billingRequest.Status = "canceled";
        billingRequest.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new BillingRequestMutationResponse(billingRequest.Uuid, billingRequest.Status);
    }

    private async Task<long> RequireAdministratorAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var isAdministrator = await dbContext.SchoolMemberships.AnyAsync(membership =>
            membership.SchoolId == schoolId
            && membership.User.Uuid == user.UserId
            && membership.Status == "active"
            && membership.MembershipRoles.Any(role =>
                role.Role.Code == "school_administrator" && !role.Role.IsPlatformRole), cancellationToken);
        if (!isAdministrator)
        {
            throw new AppException(
                "You are not authorized to manage subscription changes.", HttpStatusCode.Forbidden);
        }
        return schoolId;
    }

    private async Task<long> RequireUserIdAsync(
        AuthenticatedUser user,
        CancellationToken cancellationToken) =>
        await dbContext.Users
            .Where(candidate => candidate.Uuid == user.UserId && candidate.IsActive)
            .Select(candidate => (long?)candidate.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppException("The authenticated user was not found.", HttpStatusCode.Unauthorized);

    private async Task<JsonElement> GetUsageAsync(long schoolId, CancellationToken cancellationToken)
    {
        var teachers = await dbContext.Teachers.CountAsync(item => item.SchoolId == schoolId && item.IsActive, cancellationToken);
        var sections = await dbContext.Sections.CountAsync(item => item.SchoolId == schoolId && item.IsActive, cancellationToken);
        var users = await dbContext.SchoolMemberships.CountAsync(item => item.SchoolId == schoolId && item.Status == "active", cancellationToken);
        var scheduleVersions = await dbContext.ScheduleVersions.CountAsync(item => item.SchoolId == schoolId && item.Status != "archived", cancellationToken);
        return JsonSerializer.SerializeToElement(new
        {
            teachers,
            sections,
            users,
            schedule_versions = scheduleVersions
        });
    }

    private static string EffectiveStatus(Subscription subscription, DateTime now) =>
        subscription.Status switch
        {
            "trialing" when subscription.TrialEndsAt <= now => "expired",
            "active" when subscription.CurrentPeriodEndsAt <= now
                && subscription.GraceEndsAt > now => "grace_period",
            "active" or "grace_period"
                when (subscription.GraceEndsAt ?? subscription.CurrentPeriodEndsAt) <= now => "expired",
            _ => subscription.Status
        };

    private static bool IsWritable(Subscription subscription, DateTime now) =>
        (subscription.Status == "trialing" && subscription.TrialEndsAt > now)
        || (subscription.Status == "active" && subscription.CurrentPeriodEndsAt > now)
        || ((subscription.Status == "active" || subscription.Status == "grace_period")
            && subscription.GraceEndsAt > now);

    private static JsonElement ToEntitlementJson(IEnumerable<SubscriptionPlanEntitlement> entitlements) =>
        JsonSerializer.SerializeToElement(entitlements
            .OrderBy(entitlement => entitlement.EntitlementKey)
            .ToDictionary(
                entitlement => entitlement.EntitlementKey,
                entitlement => (object)new { enabled = entitlement.Enabled, limit = entitlement.LimitValue }));

    private static JsonElement ToEffectiveEntitlementJson(
        IEnumerable<SubscriptionPlanEntitlement> planEntitlements,
        IEnumerable<SubscriptionEntitlement> overrides)
    {
        var overrideMap = overrides.ToDictionary(entitlement => entitlement.EntitlementKey);
        return JsonSerializer.SerializeToElement(planEntitlements
            .OrderBy(entitlement => entitlement.EntitlementKey)
            .ToDictionary(
                entitlement => entitlement.EntitlementKey,
                entitlement =>
                {
                    overrideMap.TryGetValue(entitlement.EntitlementKey, out var overrideValue);
                    return (object)new
                    {
                        enabled = overrideValue?.Enabled ?? entitlement.Enabled,
                        limit = overrideValue?.LimitValue ?? entitlement.LimitValue
                    };
                }));
    }

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static DateTimeOffset? ToNullableDateTimeOffset(DateTime? value) =>
        value is null ? null : ToDateTimeOffset(value.Value);
}
