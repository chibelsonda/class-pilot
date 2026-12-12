using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.Schools.Responses;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Schools.Requests;
using ClassPilot.Api.Features.Subscriptions.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Schools.Services;

public sealed class SchoolsService(AppDbContext dbContext)
{
    public async Task<SchoolContextResponse> OnboardAsync(
        AuthenticatedUser user,
        OnboardSchoolRequest request,
        CancellationToken cancellationToken)
    {
        var appUser = await dbContext.Users
            .SingleOrDefaultAsync(candidate => candidate.Uuid == user.UserId && candidate.IsActive, cancellationToken)
            ?? throw new UnauthorizedAccessException("The authenticated account was not found.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var role = await dbContext.Roles.SingleOrDefaultAsync(
            candidate => candidate.Code == "school_administrator",
            cancellationToken);
        if (role is null)
        {
            role = new Role { Code = "school_administrator", Name = "School administrator" };
            dbContext.Roles.Add(role);
        }

        var school = new School
        {
            Name = request.Name.Trim(),
            SchoolCode = string.IsNullOrWhiteSpace(request.SchoolCode)
                ? null
                : request.SchoolCode.Trim().ToUpperInvariant(),
            Timezone = request.Timezone.Trim()
        };
        for (short grade = 7; grade <= 12; grade++)
        {
            school.GradeLevels.Add(new GradeLevel
            {
                GradeNumber = grade,
                Label = $"Grade {grade}",
                Stage = GradeLevel.StageFor(grade)
            });
        }
        var membership = new SchoolMembership
        {
            School = school,
            User = appUser,
            Status = "active"
        };
        var schoolYear = new SchoolYear
        {
            School = school,
            Name = request.SchoolYearName.Trim(),
            StartsOn = request.SchoolYearStartsOn,
            EndsOn = request.SchoolYearEndsOn,
            IsActive = true
        };
        var term = new AcademicTerm
        {
            School = school,
            SchoolYear = schoolYear,
            Name = request.TermName.Trim(),
            Sequence = 1,
            StartsOn = request.SchoolYearStartsOn,
            EndsOn = request.TermEndsOn,
            IsActive = true
        };
        membership.MembershipRoles.Add(new MembershipRole { Role = role });
        dbContext.Schools.Add(school);
        dbContext.SchoolMemberships.Add(membership);
        dbContext.SchoolYears.Add(schoolYear);
        dbContext.AcademicTerms.Add(term);

        await dbContext.SaveChangesAsync(cancellationToken);
        var trialPlan = await dbContext.SubscriptionPlans
            .SingleOrDefaultAsync(plan => plan.IsDefaultTrial && plan.IsActive, cancellationToken);
        if (trialPlan is not null)
        {
            var now = DateTime.UtcNow;
            dbContext.Subscriptions.Add(new Subscription
            {
                SchoolId = school.Id,
                PlanId = trialPlan.Id,
                Status = "trialing",
                BillingInterval = "monthly",
                StartsAt = now,
                TrialEndsAt = now.AddDays(trialPlan.TrialDays),
                CreatedByUserId = appUser.Id,
                CreatedAt = now,
                UpdatedAt = now
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);

        return new SchoolContextResponse(
            school.Uuid,
            membership.Uuid,
            school.Name,
            school.SchoolCode,
            school.Timezone,
            [role.Code],
            schoolYear.Uuid,
            schoolYear.Name,
            term.Uuid,
            term.Name);
    }

    public async Task<IReadOnlyList<SchoolContextResponse>> ListMySchoolsAsync(
        AuthenticatedUser user,
        CancellationToken cancellationToken)
    {
        var memberships = await dbContext.SchoolMemberships
            .AsNoTracking()
            .Where(membership => membership.User.Uuid == user.UserId
                && membership.Status == "active"
                && membership.School.Status == "active")
            .OrderBy(membership => membership.School.Name)
            .ThenBy(membership => membership.School.Uuid)
            .Select(membership => new
            {
                School = membership.School,
                Membership = membership,
                RoleCodes = membership.MembershipRoles
                    .OrderBy(role => role.Role.Code)
                    .Select(role => role.Role.Code)
                    .ToArray(),
                SchoolYearUuid = membership.School.SchoolYears
                    .Where(year => year.IsActive && year.ArchivedAt == null)
                    .OrderByDescending(year => year.StartsOn)
                    .Select(year => (Guid?)year.Uuid)
                    .FirstOrDefault(),
                SchoolYearName = membership.School.SchoolYears
                    .Where(year => year.IsActive && year.ArchivedAt == null)
                    .OrderByDescending(year => year.StartsOn)
                    .Select(year => year.Name)
                    .FirstOrDefault(),
                AcademicTerm = membership.School.SchoolYears
                    .Where(year => year.IsActive && year.ArchivedAt == null)
                    .OrderByDescending(year => year.StartsOn)
                    .SelectMany(year => year.AcademicTerms)
                    .Where(term => term.IsActive && term.ArchivedAt == null)
                    .OrderBy(term => term.Sequence)
                    .Select(term => new { term.Uuid, term.Name })
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return memberships.Select(item => new SchoolContextResponse(
            item.School.Uuid,
            item.Membership.Uuid,
            item.School.Name,
            item.School.SchoolCode,
            item.School.Timezone,
            item.RoleCodes,
            item.SchoolYearUuid,
            item.SchoolYearName,
            item.AcademicTerm?.Uuid,
            item.AcademicTerm?.Name)).ToArray();
    }
}
