using System.Net;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.SchoolProfiles.Requests;
using ClassPilot.Api.Features.SchoolProfiles.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchoolProfiles.Services;

public sealed class SchoolProfilesService(AppDbContext dbContext)
{
    private static readonly string[] EditableStatuses = ["active", "inactive"];

    public async Task<SchoolProfileResponse> GetAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var profile = await dbContext.Schools
            .AsNoTracking()
            .Where(school => school.Uuid == schoolUuid
                && school.Memberships.Any(membership =>
                    membership.User.Uuid == user.UserId && membership.Status == "active"))
            .Select(school => new SchoolProfileResponse(
                school.Uuid,
                school.Name,
                school.SchoolCode,
                school.SchoolType,
                school.Region,
                school.SchoolsDivision,
                school.District,
                school.Address,
                school.SchoolHeadName,
                school.ContactEmail,
                school.ContactPhone,
                school.LogoAssetUuid,
                school.SupportedGradeLevels,
                school.Timezone,
                school.Status,
                school.Memberships.Any(membership =>
                    membership.User.Uuid == user.UserId
                    && membership.Status == "active"
                    && membership.MembershipRoles.Any(role => role.Role.Code == "school_administrator"))))
            .SingleOrDefaultAsync(cancellationToken);

        return profile ?? throw NotAuthorized();
    }

    public async Task<SchoolProfileMutationResponse> SaveAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        SaveSchoolProfileRequest request,
        CancellationToken cancellationToken)
    {
        var school = await dbContext.Schools
            .Where(candidate => candidate.Uuid == schoolUuid
                && EditableStatuses.Contains(candidate.Status)
                && candidate.Memberships.Any(membership =>
                    membership.User.Uuid == user.UserId
                    && membership.Status == "active"
                    && membership.MembershipRoles.Any(role => role.Role.Code == "school_administrator")))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw NotAuthorized();

        var name = request.Name.Trim();
        if (name.Length is < 2 or > 200)
        {
            throw new AppException("School name must be between 2 and 200 characters.");
        }

        if (request.SupportedGradeLevels.Length == 0
            || request.SupportedGradeLevels.Any(level => level is < 7 or > 12))
        {
            throw new AppException("Supported grade levels must be between 7 and 12.");
        }

        school.Name = name;
        school.SchoolCode = Normalize(request.SchoolCode)?.ToUpperInvariant();
        school.SchoolType = request.SchoolType;
        school.Region = Normalize(request.Region);
        school.SchoolsDivision = Normalize(request.SchoolsDivision);
        school.District = Normalize(request.District);
        school.Address = Normalize(request.Address);
        school.SchoolHeadName = Normalize(request.SchoolHeadName);
        school.ContactEmail = Normalize(request.ContactEmail)?.ToLowerInvariant();
        school.ContactPhone = Normalize(request.ContactPhone);
        school.SupportedGradeLevels = request.SupportedGradeLevels.Distinct().Order().ToArray();
        school.Timezone = request.Timezone;
        school.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return new SchoolProfileMutationResponse(school.Uuid);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static AppException NotAuthorized() => new(
        "You are not authorized to access this school profile.", HttpStatusCode.Forbidden);
}
