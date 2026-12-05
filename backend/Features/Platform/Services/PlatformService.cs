using System.Net;
using System.Text.Json;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.Platform.Entities;
using ClassPilot.Api.Features.Platform.Requests;
using ClassPilot.Api.Features.Platform.Responses;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Subscriptions.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Platform.Services;

public sealed class PlatformService(AppDbContext dbContext)
{
    public async Task<PlatformContextResponse?> GetContextAsync(
        AuthenticatedUser user, CancellationToken cancellationToken)
    {
        var administrator = await dbContext.PlatformAdministrators
            .AsNoTracking()
            .Where(item => item.UserId == dbContext.Users
                .Where(candidate => candidate.Uuid == user.UserId && candidate.IsActive)
                .Select(candidate => candidate.Id).FirstOrDefault()
                && item.Status == "active")
            .SingleOrDefaultAsync(cancellationToken);
        return administrator is null ? null : new(administrator.Uuid, true);
    }

    public async Task<PlatformOverviewResponse> GetOverviewAsync(
        AuthenticatedUser user, CancellationToken cancellationToken)
    {
        await RequirePlatformAdministratorAsync(user, cancellationToken);
        var now = DateTime.UtcNow;
        var activeSchools = await dbContext.Schools.AsNoTracking()
            .Where(school => school.Status == "active").CountAsync(cancellationToken);
        var suspendedSchools = await dbContext.Schools.AsNoTracking()
            .Where(school => school.Status == "suspended").CountAsync(cancellationToken);
        var subscriptions = await LatestSubscriptionsAsync(cancellationToken);
        var pendingRequests = await dbContext.BillingRequests.AsNoTracking()
            .CountAsync(request => request.Status == "pending", cancellationToken);
        return new(
            activeSchools,
            suspendedSchools,
            subscriptions.Values.Count(item => item.Subscription.Status == "trialing" && item.Subscription.TrialEndsAt > now),
            subscriptions.Values.Count(item => item.Subscription.Status == "active" && item.Subscription.CurrentPeriodEndsAt > now),
            subscriptions.Values.Count(item => !IsWritable(item.Subscription, now)),
            pendingRequests);
    }

    public async Task<IReadOnlyList<PlatformSchoolResponse>> ListSchoolsAsync(
        AuthenticatedUser user, string? search, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        await RequirePlatformAdministratorAsync(user, cancellationToken);
        var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        var schoolsQuery = dbContext.Schools.AsNoTracking()
            .Where(school => school.Status != "archived");
        if (normalizedSearch is not null)
        {
            schoolsQuery = schoolsQuery.Where(school => school.Name.Contains(normalizedSearch)
                || (school.SchoolCode != null && school.SchoolCode.Contains(normalizedSearch)));
        }

        var totalCount = await schoolsQuery.LongCountAsync(cancellationToken);
        var schools = await schoolsQuery
            .OrderBy(school => school.Name).ThenBy(school => school.Uuid)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var schoolIds = schools.Select(school => school.Id).ToArray();
        var subscriptions = await LatestSubscriptionsAsync(schoolIds, cancellationToken);
        var now = DateTime.UtcNow;
        return schools.Select(school =>
        {
            subscriptions.TryGetValue(school.Id, out var subscription);
            return new PlatformSchoolResponse(
                school.Uuid, school.Name, school.SchoolCode, school.Status,
                subscription?.Plan.Name, subscription is null ? null : EffectiveStatus(subscription.Subscription, now),
                subscription is null ? null : ToDateTimeOffset(subscription.Subscription.GraceEndsAt
                    ?? subscription.Subscription.CurrentPeriodEndsAt ?? subscription.Subscription.TrialEndsAt),
                dbContext.SchoolMemberships.LongCount(item => item.SchoolId == school.Id && item.Status == "active"),
                dbContext.Teachers.LongCount(item => item.SchoolId == school.Id && item.IsActive),
                dbContext.Sections.LongCount(item => item.SchoolId == school.Id && item.IsActive),
                totalCount);
        }).ToArray();
    }

    public async Task<PlatformSchoolStatusResponse> UpdateSchoolStatusAsync(
        AuthenticatedUser user, Guid schoolUuid, UpdatePlatformSchoolStatusRequest request,
        CancellationToken cancellationToken)
    {
        var access = await RequirePlatformAdministratorAsync(user, cancellationToken);
        var school = await dbContext.Schools.SingleOrDefaultAsync(item => item.Uuid == schoolUuid
            && item.Status != "archived", cancellationToken)
            ?? throw NotFound("School was not found.");
        if (request.Status is not ("active" or "suspended"))
        {
            throw new AppException("School status is invalid.");
        }
        school.Status = request.Status;
        school.UpdatedAt = DateTime.UtcNow;
        AddAudit(access.UserId, school.Id, "platform.school_status_updated", "school", school.Uuid,
            new { status = request.Status });
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(school.Uuid, school.Status);
    }

    public async Task<IReadOnlyList<PlatformSubscriptionPlanResponse>> ListPlansAsync(
        AuthenticatedUser user, CancellationToken cancellationToken)
    {
        await RequirePlatformAdministratorAsync(user, cancellationToken);
        var plans = await dbContext.SubscriptionPlans.AsNoTracking()
            .Include(plan => plan.Entitlements)
            .OrderBy(plan => plan.SortOrder).ThenBy(plan => plan.Name)
            .ToListAsync(cancellationToken);
        return plans.Select(plan => new PlatformSubscriptionPlanResponse(
            plan.Uuid, plan.Code, plan.Name, plan.Description, plan.Currency,
            plan.MonthlyPriceMinor, plan.AnnualPriceMinor, plan.TrialDays, plan.IsActive,
            ToEntitlementJson(plan.Entitlements))).ToArray();
    }

    public async Task<PlatformPlanMutationResponse> SavePlanAsync(
        AuthenticatedUser user, SavePlatformSubscriptionPlanRequest request,
        CancellationToken cancellationToken)
    {
        var access = await RequirePlatformAdministratorAsync(user, cancellationToken);
        if (request.Entitlements.ValueKind != JsonValueKind.Object)
        {
            throw new AppException("Entitlements must be a JSON object.");
        }
        var code = request.Code.Trim().ToLowerInvariant();
        var name = request.Name.Trim();
        var plan = request.PlanUuid.HasValue
            ? await dbContext.SubscriptionPlans.SingleOrDefaultAsync(item => item.Uuid == request.PlanUuid.Value, cancellationToken)
            : null;
        if (request.PlanUuid.HasValue && plan is null)
        {
            throw NotFound("Subscription plan was not found.");
        }
        plan ??= new SubscriptionPlan { Code = code, SortOrder = 100, CreatedAt = DateTime.UtcNow };
        if (plan.IsDefaultTrial && !request.IsActive)
        {
            throw new AppException("The default trial plan must remain active.");
        }
        plan.Code = code;
        plan.Name = name;
        plan.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        plan.Currency = request.Currency.Trim().ToUpperInvariant();
        plan.MonthlyPriceMinor = request.MonthlyPriceMinor;
        plan.AnnualPriceMinor = request.AnnualPriceMinor;
        plan.TrialDays = checked((short)request.TrialDays);
        plan.IsActive = request.IsActive;
        plan.UpdatedAt = DateTime.UtcNow;
        if (plan.Id == 0) dbContext.SubscriptionPlans.Add(plan);
        else dbContext.SubscriptionPlanEntitlements.RemoveRange(
            dbContext.SubscriptionPlanEntitlements.Where(item => item.PlanId == plan.Id));
        foreach (var entitlement in request.Entitlements.EnumerateObject())
        {
            if (entitlement.Value.ValueKind != JsonValueKind.Object
                || !IsValidEntitlementKey(entitlement.Name))
            {
                throw new AppException("Each entitlement must be an object with a valid key.");
            }
            var enabled = !entitlement.Value.TryGetProperty("enabled", out var enabledValue)
                || enabledValue.ValueKind == JsonValueKind.True;
            int? limit = null;
            if (entitlement.Value.TryGetProperty("limit", out var limitValue)
                && limitValue.ValueKind != JsonValueKind.Null)
            {
                if (limitValue.ValueKind != JsonValueKind.Number || !limitValue.TryGetInt32(out var parsedLimit) || parsedLimit < 0)
                    throw new AppException("Entitlement limits must be non-negative integers.");
                limit = parsedLimit;
            }
            plan.Entitlements.Add(new SubscriptionPlanEntitlement
            {
                Plan = plan,
                EntitlementKey = entitlement.Name,
                Enabled = enabled,
                LimitValue = limit,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        AddAudit(access.UserId, null, "platform.subscription_plan_saved", "subscription_plan", plan.Uuid,
            new { code = plan.Code, active = plan.IsActive });
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(plan.Uuid, plan.Code, plan.Name);
    }

    public async Task<IReadOnlyList<PlatformBillingRequestResponse>> ListBillingRequestsAsync(
        AuthenticatedUser user, string status, int limit, CancellationToken cancellationToken)
    {
        await RequirePlatformAdministratorAsync(user, cancellationToken);
        var normalizedStatus = status.Trim().ToLowerInvariant();
        if (normalizedStatus is not ("pending" or "approved" or "rejected" or "canceled" or "all"))
            throw new AppException("Billing request status is invalid.");
        var query = dbContext.BillingRequests.AsNoTracking()
            .Include(request => request.RequestedPlan)
            .Include(request => request.School)
            .AsQueryable();
        if (normalizedStatus != "all") query = query.Where(request => request.Status == normalizedStatus);
        var requests = await query.OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Uuid).Take(limit).ToListAsync(cancellationToken);
        return requests.Select(request => new PlatformBillingRequestResponse(
            request.Uuid, request.School.Uuid, request.School.Name, request.RequestedPlan.Uuid,
            request.RequestedPlan.Name, request.RequestedInterval, request.Status, request.Notes,
            ToDateTimeOffset(request.CreatedAt))).ToArray();
    }

    public async Task<PlatformBillingReviewResponse> ReviewBillingRequestAsync(
        AuthenticatedUser user, Guid requestUuid, ReviewPlatformBillingRequest request,
        CancellationToken cancellationToken)
    {
        var access = await RequirePlatformAdministratorAsync(user, cancellationToken);
        if (request.Decision is not ("approved" or "rejected")) throw new AppException("Billing decision is invalid.");
        var now = DateTime.UtcNow;
        var billingRequest = await dbContext.BillingRequests
            .Include(item => item.RequestedPlan)
            .SingleOrDefaultAsync(item => item.Uuid == requestUuid && item.Status == "pending", cancellationToken)
            ?? throw NotFound("Pending billing request was not found.");
        DateTime? periodEndsAt = request.PeriodEndsAt?.UtcDateTime;
        if (request.Decision == "approved" && (periodEndsAt is null || periodEndsAt <= now || request.GraceDays is < 0 or > 30))
            throw new AppException("Approved billing requests require a future period end and 0 to 30 grace days.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        Subscription? subscription = null;
        if (request.Decision == "approved")
        {
            var activeSubscriptions = await dbContext.Subscriptions
                .Where(item => item.SchoolId == billingRequest.SchoolId
                    && (item.Status == "trialing" || item.Status == "active" || item.Status == "grace_period"))
                .ToListAsync(cancellationToken);
            foreach (var item in activeSubscriptions)
            {
                item.Status = "expired";
                item.CanceledAt = now;
                item.UpdatedAt = now;
            }
            subscription = new Subscription
            {
                SchoolId = billingRequest.SchoolId,
                PlanId = billingRequest.RequestedPlanId,
                Status = "active",
                BillingInterval = billingRequest.RequestedInterval,
                StartsAt = now,
                CurrentPeriodEndsAt = periodEndsAt,
                GraceEndsAt = periodEndsAt!.Value.AddDays(request.GraceDays),
                ProviderCode = "manual",
                ExternalReference = Clean(request.ExternalReference),
                CreatedByUserId = access.UserId,
                CreatedAt = now,
                UpdatedAt = now
            };
            dbContext.Subscriptions.Add(subscription);
        }
        billingRequest.Status = request.Decision;
        billingRequest.ReviewedByUserId = access.UserId;
        billingRequest.ReviewedAt = now;
        billingRequest.ReviewNotes = Clean(request.ReviewNotes);
        billingRequest.ExternalReference = Clean(request.ExternalReference);
        billingRequest.UpdatedAt = now;
        AddAudit(access.UserId, billingRequest.SchoolId, "platform.billing_request_reviewed", "billing_request",
            billingRequest.Uuid, new { decision = request.Decision });
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(billingRequest.Uuid, billingRequest.Status, subscription?.Uuid);
    }

    public async Task<IReadOnlyList<PlatformAuditLogResponse>> ListAuditLogsAsync(
        AuthenticatedUser user, string? action, int page, int pageSize, CancellationToken cancellationToken)
    {
        await RequirePlatformAdministratorAsync(user, cancellationToken);
        var query = dbContext.PlatformAuditLogs.AsNoTracking().Include(item => item.School).AsQueryable();
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(item => item.Action == action.Trim());
        var total = await query.LongCountAsync(cancellationToken);
        var logs = await query.OrderByDescending(item => item.CreatedAt).ThenBy(item => item.Uuid)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return logs.Select(item => new PlatformAuditLogResponse(
            item.Uuid, item.Action, item.ResourceType, item.ResourceUuid, item.School?.Uuid,
            item.School?.Name, ParseJson(item.ChangeSummary), item.CorrelationUuid,
            ToDateTimeOffset(item.CreatedAt), total)).ToArray();
    }

    public async Task<IReadOnlyList<PlatformCurriculumReviewResponse>> ListCurriculumReviewsAsync(
        AuthenticatedUser user, string status, int limit, CancellationToken cancellationToken)
    {
        await RequirePlatformAdministratorAsync(user, cancellationToken);
        var normalizedStatus = status.Trim().ToLowerInvariant();
        if (normalizedStatus is not ("pending_review" or "verified" or "unverified" or "sample" or "all"))
            throw new AppException("Curriculum review status is invalid.");
        var query = dbContext.CurriculumVersions.AsNoTracking()
            .Include(item => item.Curriculum)
            .Include(item => item.Requirements)
            .AsQueryable();
        if (normalizedStatus != "all") query = query.Where(item => item.VerificationStatus == normalizedStatus);
        var versions = await query.OrderByDescending(item => item.UpdatedAt)
            .ThenBy(item => item.Uuid).Take(limit).ToListAsync(cancellationToken);
        var schoolIds = versions.Select(item => item.SchoolId).Distinct().ToArray();
        var schools = await dbContext.Schools.AsNoTracking().Where(item => schoolIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        return versions.Select(version => new PlatformCurriculumReviewResponse(
            schools[version.SchoolId].Uuid, schools[version.SchoolId].Name,
            version.Curriculum.Uuid, version.Curriculum.Name, version.Uuid, version.VersionLabel,
            version.EffectiveFrom, version.EffectiveTo, version.VerificationStatus, version.PolicyReference,
            version.Requirements.LongCount(item => item.IsActive && item.ArchivedAt == null),
            version.ReviewDecision, version.ReviewNotes, ToNullableDateTimeOffset(version.ReviewedAt),
            ToDateTimeOffset(version.UpdatedAt))).ToArray();
    }

    public async Task<PlatformCurriculumReviewMutationResponse> ReviewCurriculumAsync(
        AuthenticatedUser user, Guid versionUuid, ReviewPlatformCurriculumRequest request,
        CancellationToken cancellationToken)
    {
        var access = await RequirePlatformAdministratorAsync(user, cancellationToken);
        var notes = request.ReviewNotes.Trim();
        if (request.Decision is not ("approved" or "rejected") || notes.Length is < 10 or > 1000)
            throw new AppException("Curriculum review decision or notes are invalid.");
        var version = await dbContext.CurriculumVersions.Include(item => item.Requirements)
            .SingleOrDefaultAsync(item => item.Uuid == versionUuid && item.VerificationStatus == "pending_review", cancellationToken)
            ?? throw NotFound("Pending curriculum version was not found.");
        if (request.Decision == "approved")
        {
            if (version.EffectiveFrom is null || version.Requirements.LongCount(item => item.IsActive && item.ArchivedAt == null) < 1
                || string.IsNullOrWhiteSpace(version.PolicyReference)
                || !version.PolicyReference.StartsWith("https://www.deped.gov.ph/", StringComparison.Ordinal))
                throw new AppException("Verification requires an effective start date, an active requirement, and an official DepEd source URL.");
            version.VerificationStatus = "verified";
        }
        else version.VerificationStatus = "unverified";
        var now = DateTime.UtcNow;
        version.ReviewDecision = request.Decision;
        version.ReviewedByUserId = access.UserId;
        version.ReviewedAt = now;
        version.ReviewNotes = notes;
        version.UpdatedAt = now;
        AddAudit(access.UserId, version.SchoolId, $"platform.curriculum_version_{request.Decision}",
            "curriculum_version", version.Uuid, new { decision = request.Decision, verification_status = version.VerificationStatus });
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(version.Uuid, version.VerificationStatus, ToDateTimeOffset(now));
    }

    private async Task<PlatformAccess> RequirePlatformAdministratorAsync(
        AuthenticatedUser user, CancellationToken cancellationToken)
    {
        var access = await dbContext.PlatformAdministrators.AsNoTracking()
            .Where(item => item.Status == "active" && item.User.IsActive && item.User.Uuid == user.UserId)
            .Select(item => new PlatformAccess(item.UserId, item.Uuid))
            .SingleOrDefaultAsync(cancellationToken);
        return access ?? throw new AppException("Platform administrator access required.", HttpStatusCode.Forbidden);
    }

    private async Task<Dictionary<long, SubscriptionWithPlan>> LatestSubscriptionsAsync(
        CancellationToken cancellationToken) =>
        await LatestSubscriptionsAsync(null, cancellationToken);

    private async Task<Dictionary<long, SubscriptionWithPlan>> LatestSubscriptionsAsync(
        long[]? schoolIds, CancellationToken cancellationToken)
    {
        var query = dbContext.Subscriptions.AsNoTracking().Include(item => item.Plan).AsQueryable();
        if (schoolIds is not null) query = query.Where(item => schoolIds.Contains(item.SchoolId));
        var items = await query.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .ToListAsync(cancellationToken);
        return items.GroupBy(item => item.SchoolId).ToDictionary(group => group.Key,
            group => new SubscriptionWithPlan(group.First(), group.First().Plan));
    }

    private void AddAudit(long actorUserId, long? schoolId, string action, string resourceType,
        Guid? resourceUuid, object summary) => dbContext.PlatformAuditLogs.Add(new PlatformAuditLog
        {
            ActorUserId = actorUserId,
            SchoolId = schoolId,
            Action = action,
            ResourceType = resourceType,
            ResourceUuid = resourceUuid,
            ChangeSummary = JsonSerializer.Serialize(summary),
            CreatedAt = DateTime.UtcNow
        });

    private static JsonElement ToEntitlementJson(IEnumerable<SubscriptionPlanEntitlement> entitlements) =>
        JsonSerializer.SerializeToElement(entitlements.OrderBy(item => item.EntitlementKey)
            .ToDictionary(item => item.EntitlementKey, item => (object)new { enabled = item.Enabled, limit = item.LimitValue }));

    private static JsonElement ParseJson(string value) =>
        JsonDocument.Parse(string.IsNullOrWhiteSpace(value) ? "{}" : value).RootElement.Clone();

    private static bool IsValidEntitlementKey(string value) => value.Length is >= 1 and <= 100
        && value[0] is >= 'a' and <= 'z' && value.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');

    private static bool IsWritable(Subscription subscription, DateTime now) =>
        (subscription.Status == "trialing" && subscription.TrialEndsAt > now)
        || (subscription.Status == "active" && subscription.CurrentPeriodEndsAt > now)
        || ((subscription.Status is "active" or "grace_period") && subscription.GraceEndsAt > now);

    private static string EffectiveStatus(Subscription subscription, DateTime now) =>
        subscription.Status switch
        {
            "trialing" when subscription.TrialEndsAt <= now => "expired",
            "active" when subscription.CurrentPeriodEndsAt <= now && subscription.GraceEndsAt > now => "grace_period",
            "active" or "grace_period" when (subscription.GraceEndsAt ?? subscription.CurrentPeriodEndsAt) <= now => "expired",
            _ => subscription.Status
        };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static DateTimeOffset ToDateTimeOffset(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    private static DateTimeOffset? ToDateTimeOffset(DateTime? value) => value is null ? null : ToDateTimeOffset(value.Value);
    private static DateTimeOffset? ToNullableDateTimeOffset(DateTime? value) => ToDateTimeOffset(value);
    private static AppException NotFound(string message) => new(message, HttpStatusCode.NotFound);

    private sealed record PlatformAccess(long UserId, Guid AdministratorUuid);
    private sealed record SubscriptionWithPlan(Subscription Subscription, SubscriptionPlan Plan);
}
