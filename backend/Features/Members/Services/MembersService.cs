using System.Net;
using System.Security.Cryptography;
using System.Text;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Members.Entities;
using ClassPilot.Api.Features.Members.Requests;
using ClassPilot.Api.Features.Members.Responses;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Schools.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Members.Services;

public sealed class MembersService(AppDbContext dbContext)
{
    private static readonly string[] AllowedRoleCodes =
    [
        "school_administrator", "principal", "school_scheduler", "department_head", "teacher", "viewer"
    ];

    public async Task<IReadOnlyList<SchoolMemberResponse>> ListMembersAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(user, schoolUuid, cancellationToken);

        var members = await dbContext.SchoolMemberships
            .AsNoTracking()
            .Where(membership => membership.School.Uuid == schoolUuid
                && (membership.Status == "active" || membership.Status == "suspended"))
            .OrderBy(membership => membership.Status == "active" ? 0 : 1)
            .ThenBy(membership => membership.User.DisplayName.ToLower())
            .ThenBy(membership => membership.Uuid)
            .Select(membership => new
            {
                MembershipUuid = membership.Uuid,
                DisplayName = string.IsNullOrWhiteSpace(membership.User.DisplayName)
                    ? membership.User.Email
                    : membership.User.DisplayName,
                membership.User.Email,
                membership.Status,
                RoleCodes = membership.MembershipRoles
                    .Where(role => !role.Role.IsPlatformRole)
                    .OrderBy(role => role.Role.Name)
                    .Select(role => role.Role.Code)
                    .ToArray(),
                IsCurrentUser = membership.User.Uuid == user.UserId,
                membership.CreatedAt,
                membership.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return members.Select(member => new SchoolMemberResponse(
            member.MembershipUuid,
            member.DisplayName,
            member.Email,
            member.Status,
            member.RoleCodes,
            member.IsCurrentUser,
            ToDateTimeOffset(member.CreatedAt),
            ToDateTimeOffset(member.UpdatedAt))).ToArray();
    }

    public async Task<SchoolMemberResponse> UpdateMemberAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid membershipUuid,
        UpdateSchoolMemberRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(user, schoolUuid, cancellationToken);

        var membership = await dbContext.SchoolMemberships
            .Include(candidate => candidate.User)
            .Include(candidate => candidate.MembershipRoles)
            .ThenInclude(membershipRole => membershipRole.Role)
            .SingleOrDefaultAsync(candidate => candidate.School.Uuid == schoolUuid
                && candidate.Uuid == membershipUuid
                && (candidate.Status == "active" || candidate.Status == "suspended"), cancellationToken)
            ?? throw new AppException("The school member was not found.", HttpStatusCode.NotFound);

        if (membership.User.Uuid == user.UserId)
        {
            throw new AppException(
                "Use another school administrator to change your own access.",
                HttpStatusCode.Conflict);
        }

        if (request.Status is not ("active" or "suspended"))
        {
            throw new AppException("Member status must be active or suspended.");
        }

        var roleCodes = request.RoleCodes
            .Select(roleCode => roleCode.Trim())
            .Where(roleCode => roleCode.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (roleCodes.Length is < 1 or > 6 || roleCodes.Any(code => !AllowedRoleCodes.Contains(code, StringComparer.Ordinal)))
        {
            throw new AppException("Select between one and six school roles.");
        }

        var roles = await dbContext.Roles
            .Where(role => roleCodes.Contains(role.Code) && !role.IsPlatformRole)
            .ToListAsync(cancellationToken);
        if (roles.Count != roleCodes.Length)
        {
            throw new AppException("One or more roles are not available for school members.");
        }

        var isAdministrator = membership.MembershipRoles.Any(role => role.Role.Code == "school_administrator");
        var retainsAdministrator = roleCodes.Contains("school_administrator", StringComparer.Ordinal);
        if (isAdministrator && (!retainsAdministrator || request.Status != "active"))
        {
            var anotherAdministratorExists = await dbContext.SchoolMemberships
                .AnyAsync(candidate => candidate.School.Uuid == schoolUuid
                    && candidate.Id != membership.Id
                    && candidate.Status == "active"
                    && candidate.MembershipRoles.Any(role => role.Role.Code == "school_administrator"),
                    cancellationToken);
            if (!anotherAdministratorExists)
            {
                throw new AppException(
                    "A school must retain at least one active administrator.",
                    HttpStatusCode.Conflict);
            }
        }

        membership.Status = request.Status;
        membership.UpdatedAt = DateTime.UtcNow;
        dbContext.MembershipRoles.RemoveRange(membership.MembershipRoles);
        membership.MembershipRoles = roles
            .OrderBy(role => role.Name)
            .Select(role => new MembershipRole
            {
                Membership = membership,
                Role = role
            })
            .ToList();

        await dbContext.SaveChangesAsync(cancellationToken);

        return new SchoolMemberResponse(
            membership.Uuid,
            string.IsNullOrWhiteSpace(membership.User.DisplayName)
                ? membership.User.Email
                : membership.User.DisplayName,
            membership.User.Email,
            membership.Status,
            roles.OrderBy(role => role.Name).Select(role => role.Code).ToArray(),
            false,
            ToDateTimeOffset(membership.CreatedAt),
            ToDateTimeOffset(membership.UpdatedAt));
    }

    public async Task<IReadOnlyList<InvitationResponse>> ListInvitationsAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(user, schoolUuid, cancellationToken);
        var now = DateTime.UtcNow;

        var invitations = await dbContext.SchoolInvitations
            .AsNoTracking()
            .Where(invitation => invitation.School.Uuid == schoolUuid)
            .OrderByDescending(invitation => invitation.CreatedAt)
            .ThenBy(invitation => invitation.Uuid)
            .Select(invitation => new
            {
                InvitationUuid = invitation.Uuid,
                invitation.Email,
                RoleCode = invitation.Role.Code,
                Status = invitation.Status == "pending" && invitation.ExpiresAt <= now
                    ? "expired"
                    : invitation.Status,
                invitation.ExpiresAt,
                invitation.CreatedAt,
                invitation.DeliveryStatus,
                invitation.DeliveryAttempts,
                invitation.LastDeliveryAt,
                invitation.DeliveredAt,
                invitation.LastDeliveryError
            })
            .ToListAsync(cancellationToken);

        return invitations.Select(invitation => new InvitationResponse(
            invitation.InvitationUuid,
            invitation.Email,
            invitation.RoleCode,
            invitation.Status,
            ToDateTimeOffset(invitation.ExpiresAt),
            ToDateTimeOffset(invitation.CreatedAt),
            invitation.DeliveryStatus,
            invitation.DeliveryAttempts,
            ToNullableDateTimeOffset(invitation.LastDeliveryAt),
            ToNullableDateTimeOffset(invitation.DeliveredAt),
            invitation.LastDeliveryError)).ToArray();
    }

    public async Task<CreatedInvitationResponse> InviteMemberAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        InviteSchoolMemberRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(user, schoolUuid, cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        var role = await dbContext.Roles
            .SingleOrDefaultAsync(candidate => candidate.Code == request.RoleCode
                && !candidate.IsPlatformRole, cancellationToken)
            ?? throw new AppException("Role is not available for school invitations.");
        var invitedBy = await dbContext.Users
            .SingleOrDefaultAsync(candidate => candidate.Uuid == user.UserId && candidate.IsActive, cancellationToken)
            ?? throw new AppException("The authenticated account was not found.", HttpStatusCode.Unauthorized);
        var school = await dbContext.Schools
            .SingleOrDefaultAsync(candidate => candidate.Uuid == schoolUuid, cancellationToken)
            ?? throw new AppException("The school was not found.", HttpStatusCode.NotFound);

        var now = DateTime.UtcNow;
        var existingInvitation = await dbContext.SchoolInvitations
            .Where(invitation => invitation.SchoolId == school.Id
                && invitation.Email == email
                && invitation.Status == "pending")
            .ToListAsync(cancellationToken);
        foreach (var invitation in existingInvitation)
        {
            invitation.Status = invitation.ExpiresAt <= now ? "expired" : "revoked";
            invitation.UpdatedAt = now;
        }

        var claimCode = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var invitationToCreate = new SchoolInvitation
        {
            School = school,
            Email = email,
            Role = role,
            TokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(claimCode)),
            Status = "pending",
            ExpiresAt = now.AddDays(request.ExpiresInDays),
            InvitedByUser = invitedBy,
            DeliveryStatus = "pending",
            DeliveryAttempts = 0,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.SchoolInvitations.Add(invitationToCreate);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreatedInvitationResponse(
            invitationToCreate.Uuid,
            invitationToCreate.Email,
            role.Code,
            ToDateTimeOffset(invitationToCreate.ExpiresAt),
            claimCode,
            invitationToCreate.DeliveryStatus,
            null);
    }

    public async Task<InvitationMutationResponse> RevokeInvitationAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid invitationUuid,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(user, schoolUuid, cancellationToken);

        var invitation = await dbContext.SchoolInvitations
            .SingleOrDefaultAsync(candidate => candidate.School.Uuid == schoolUuid
                && candidate.Uuid == invitationUuid
                && candidate.Status == "pending", cancellationToken)
            ?? throw new AppException("The pending invitation was not found.", HttpStatusCode.NotFound);

        invitation.Status = "revoked";
        invitation.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new InvitationMutationResponse(invitation.Uuid, invitation.Status);
    }

    public async Task<SchoolContextResponse> ClaimInvitationAsync(
        AuthenticatedUser user,
        ClaimSchoolInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var appUser = await dbContext.Users
            .SingleOrDefaultAsync(candidate => candidate.Uuid == user.UserId && candidate.IsActive, cancellationToken)
            ?? throw new AppException("The authenticated account was not found.", HttpStatusCode.Unauthorized);
        var now = DateTime.UtcNow;
        var tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(request.ClaimCode.Trim()));

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var invitation = await dbContext.SchoolInvitations
            .Include(candidate => candidate.School)
            .Include(candidate => candidate.Role)
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash
                && candidate.Status == "pending"
                && candidate.ExpiresAt > now
                && candidate.Email == appUser.Email, cancellationToken)
            ?? throw new AppException("The invitation is invalid, expired, or belongs to another email address.");

        var membership = await dbContext.SchoolMemberships
            .Include(candidate => candidate.MembershipRoles)
            .SingleOrDefaultAsync(candidate => candidate.SchoolId == invitation.SchoolId
                && candidate.UserId == appUser.Id, cancellationToken);
        if (membership is null)
        {
            membership = new SchoolMembership
            {
                SchoolId = invitation.SchoolId,
                UserId = appUser.Id,
                Status = "active",
                CreatedAt = now,
                UpdatedAt = now
            };
            dbContext.SchoolMemberships.Add(membership);
        }
        else
        {
            membership.Status = "active";
            membership.UpdatedAt = now;
        }

        if (!membership.MembershipRoles.Any(role => role.RoleId == invitation.RoleId))
        {
            membership.MembershipRoles.Add(new MembershipRole
            {
                Membership = membership,
                Role = invitation.Role
            });
        }

        invitation.Status = "accepted";
        invitation.AcceptedByUserId = appUser.Id;
        invitation.AcceptedAt = now;
        invitation.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);

        var context = await dbContext.SchoolMemberships
            .AsNoTracking()
            .Where(candidate => candidate.Id == membership.Id)
            .Select(candidate => new
            {
                School = candidate.School,
                Membership = candidate,
                RoleCodes = candidate.MembershipRoles
                    .Where(role => !role.Role.IsPlatformRole)
                    .OrderBy(role => role.Role.Code)
                    .Select(role => role.Role.Code)
                    .ToArray(),
                SchoolYear = candidate.School.SchoolYears
                    .Where(year => year.IsActive && year.ArchivedAt == null)
                    .OrderByDescending(year => year.StartsOn)
                    .Select(year => new { year.Uuid, year.Name, year.Id })
                    .FirstOrDefault()
            })
            .SingleAsync(cancellationToken);
        var term = context.SchoolYear is null
            ? null
            : await dbContext.AcademicTerms
                .AsNoTracking()
                .Where(candidate => candidate.SchoolYearId == context.SchoolYear.Id
                    && candidate.IsActive
                    && candidate.ArchivedAt == null)
                .OrderBy(candidate => candidate.Sequence)
                .Select(candidate => new { candidate.Uuid, candidate.Name })
                .FirstOrDefaultAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return new SchoolContextResponse(
            context.School.Uuid,
            context.Membership.Uuid,
            context.School.Name,
            context.School.SchoolCode,
            context.School.Timezone,
            context.RoleCodes,
            context.SchoolYear?.Uuid,
            context.SchoolYear?.Name,
            term?.Uuid,
            term?.Name);
    }

    private async Task EnsureCanManageAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var canManage = await dbContext.SchoolMemberships
            .AnyAsync(membership => membership.School.Uuid == schoolUuid
                && membership.User.Uuid == user.UserId
                && membership.Status == "active"
                && membership.MembershipRoles.Any(role =>
                    role.Role.Code == "school_administrator" && !role.Role.IsPlatformRole),
                cancellationToken);
        if (!canManage)
        {
            throw new AppException(
                "You are not authorized to manage members for this school.",
                HttpStatusCode.Forbidden);
        }
    }

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static DateTimeOffset? ToNullableDateTimeOffset(DateTime? value) =>
        value is null ? null : ToDateTimeOffset(value.Value);
}
