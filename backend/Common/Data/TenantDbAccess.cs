using System.Net;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Common.Data;

public sealed class TenantDbAccess(AppDbContext dbContext)
{
    public async Task<long> RequireSchoolIdAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await dbContext.SchoolMemberships
            .Where(membership => membership.User.Uuid == user.UserId
                && membership.Status == "active"
                && membership.School.Uuid == schoolUuid
                && membership.School.Status == "active")
            .Select(membership => (long?)membership.SchoolId)
            .SingleOrDefaultAsync(cancellationToken);

        return schoolId ?? throw new AppException(
            "You are not authorized to access this school.", HttpStatusCode.Forbidden);
    }

    public async Task<PagedResponse<T>> PageAsync<T>(
        IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return new PagedResponse<T>(items, total);
    }
}
