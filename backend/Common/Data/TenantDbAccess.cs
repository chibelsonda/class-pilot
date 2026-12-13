using System.Data;
using System.Net;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Common.Data;

public sealed class TenantDbAccess(AppDbContext dbContext)
{
    public static IReadOnlyCollection<string> SchedulingEditors { get; } =
        ["school_administrator", "school_scheduler"];

    public static IReadOnlyCollection<string> ScheduleReviewers { get; } =
        ["school_administrator", "principal"];

    public async Task<long> RequireSchoolIdAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken) =>
        (await RequireMembershipAsync(user, schoolUuid, null, cancellationToken)).SchoolId;

    public async Task<long> RequireSchedulingEditorAsync(
        AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken) =>
        (await RequireMembershipAsync(user, schoolUuid, SchedulingEditors, cancellationToken)).SchoolId;

    public async Task<SchoolAccess> RequireMembershipAsync(
        AuthenticatedUser user, Guid schoolUuid, IReadOnlyCollection<string>? allowedRoles,
        CancellationToken cancellationToken)
    {
        var memberships = dbContext.SchoolMemberships
            .Where(membership => membership.User.Uuid == user.UserId
                && membership.User.IsActive
                && membership.Status == "active"
                && membership.School.Uuid == schoolUuid
                && membership.School.Status == "active");
        if (allowedRoles is not null)
        {
            memberships = memberships.Where(membership => membership.MembershipRoles.Any(role =>
                !role.Role.IsPlatformRole && allowedRoles.Contains(role.Role.Code)));
        }

        var access = await memberships
            .Select(membership => new SchoolAccess(membership.SchoolId, membership.UserId))
            .SingleOrDefaultAsync(cancellationToken);

        return access ?? throw new AppException(
            "Your school membership does not allow this action.", HttpStatusCode.Forbidden);
    }

    public sealed record SchoolAccess(long SchoolId, long UserId);

    public async Task<PagedResponse<T>> PageAsync<T>(
        IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead, cancellationToken);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new PagedResponse<T>(items, total);
    }
}
