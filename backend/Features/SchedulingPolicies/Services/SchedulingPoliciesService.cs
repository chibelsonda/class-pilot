using System.Net;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.SchedulingPolicies.Entities;
using ClassPilot.Api.Features.SchedulingPolicies.Requests;
using ClassPilot.Api.Features.SchedulingPolicies.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchedulingPolicies.Services;

public sealed class SchedulingPoliciesService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<IReadOnlyList<SchedulingPolicyResponse>> ListAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var termId = await RequireTermIdAsync(schoolId, academicTermUuid, cancellationToken);
        var assignedPolicyId = await dbContext.AcademicTermPolicyProfiles.AsNoTracking()
            .Where(assignment => assignment.SchoolId == schoolId && assignment.AcademicTermId == termId)
            .Select(assignment => (long?)assignment.PolicyProfileId)
            .SingleOrDefaultAsync(cancellationToken);
        return await dbContext.SchedulingPolicyProfiles.AsNoTracking()
            .Where(profile => profile.SchoolId == schoolId && profile.IsActive && profile.ArchivedAt == null)
            .OrderByDescending(profile => profile.Id == assignedPolicyId)
            .ThenBy(profile => profile.Name)
            .ThenBy(profile => profile.Uuid)
            .Select(profile => ToResponse(profile, profile.Id == assignedPolicyId))
            .ToListAsync(cancellationToken);
    }

    public async Task<Guid> SaveAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid? policyUuid,
        SaveSchedulingPolicyRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var profile = policyUuid.HasValue
            ? await dbContext.SchedulingPolicyProfiles.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.Uuid == policyUuid.Value && item.ArchivedAt == null,
                cancellationToken)
            : null;
        if (policyUuid.HasValue && profile is null)
        {
            throw new AppException("Scheduling policy was not found in this school.", HttpStatusCode.NotFound);
        }
        profile ??= new SchedulingPolicyProfile { SchoolId = schoolId };
        profile.Name = request.Name.Trim();
        profile.OptimizationPreset = request.OptimizationPreset.Trim().ToLowerInvariant();
        profile.MaxConsecutivePeriods = request.MaxConsecutivePeriods;
        profile.MinimizeTeacherGapsWeight = request.MinimizeTeacherGapsWeight;
        profile.MinimizeSectionGapsWeight = request.MinimizeSectionGapsWeight;
        profile.DistributeSubjectsWeight = request.DistributeSubjectsWeight;
        profile.MinimizeRoomTransfersWeight = request.MinimizeRoomTransfersWeight;
        profile.PreferredPeriodsWeight = request.PreferredPeriodsWeight;
        profile.ReduceConsecutiveWeight = request.ReduceConsecutiveWeight;
        profile.DesignatedRoomsWeight = request.DesignatedRoomsWeight;
        profile.BalanceEarlyLateWeight = request.BalanceEarlyLateWeight;
        profile.PreserveExistingWeight = request.PreserveExistingWeight;
        profile.UpdatedAt = DateTime.UtcNow;
        if (profile.Id == 0) dbContext.SchedulingPolicyProfiles.Add(profile);
        await dbContext.SaveChangesAsync(cancellationToken);
        return profile.Uuid;
    }

    public async Task AssignAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, Guid policyUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var termId = await RequireTermIdAsync(schoolId, academicTermUuid, cancellationToken);
        var profile = await dbContext.SchedulingPolicyProfiles.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == policyUuid && item.IsActive && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Scheduling policy was not found in this school.");
        var assignment = await dbContext.AcademicTermPolicyProfiles.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.AcademicTermId == termId, cancellationToken);
        var isNewAssignment = assignment is null;
        assignment ??= new AcademicTermPolicyProfile
        {
            SchoolId = schoolId,
            AcademicTermId = termId
        };
        assignment.PolicyProfileId = profile.Id;
        assignment.AssignedBy = user.UserId;
        assignment.AssignedAt = DateTime.UtcNow;
        if (isNewAssignment) dbContext.AcademicTermPolicyProfiles.Add(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ArchiveAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid policyUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var profile = await dbContext.SchedulingPolicyProfiles.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == policyUuid && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Scheduling policy was not found in this school.", HttpStatusCode.NotFound);
        if (await dbContext.AcademicTermPolicyProfiles.AnyAsync(item =>
            item.SchoolId == schoolId && item.PolicyProfileId == profile.Id, cancellationToken))
        {
            throw new AppException("Assign a different policy to every linked term before archiving this profile.");
        }
        profile.IsActive = false;
        profile.ArchivedAt = DateTime.UtcNow;
        profile.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<long> RequireTermIdAsync(
        long schoolId, Guid termUuid, CancellationToken cancellationToken) =>
        await dbContext.AcademicTerms
            .Where(term => term.SchoolId == schoolId && term.Uuid == termUuid && term.ArchivedAt == null)
            .Select(term => (long?)term.Id)
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new AppException("Academic term was not found in this school.", HttpStatusCode.BadRequest);

    private static SchedulingPolicyResponse ToResponse(
        SchedulingPolicyProfile profile, bool isTermActive) => new(
            profile.Uuid,
            profile.Name,
            profile.OptimizationPreset,
            profile.MaxConsecutivePeriods,
            profile.MinimizeTeacherGapsWeight,
            profile.MinimizeSectionGapsWeight,
            profile.DistributeSubjectsWeight,
            profile.MinimizeRoomTransfersWeight,
            profile.PreferredPeriodsWeight,
            profile.ReduceConsecutiveWeight,
            profile.DesignatedRoomsWeight,
            profile.BalanceEarlyLateWeight,
            profile.PreserveExistingWeight,
            isTermActive,
            new DateTimeOffset(profile.UpdatedAt.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(profile.UpdatedAt, DateTimeKind.Utc) : profile.UpdatedAt));
}
