using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.Members.Entities;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Departments.Entities;
using ClassPilot.Api.Features.Rooms.Entities;
using ClassPilot.Api.Features.Sections.Entities;
using ClassPilot.Api.Features.Subjects.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.SchedulingPolicies.Entities;
using ClassPilot.Api.Features.Schedules.Entities;
using ClassPilot.Api.Features.Notifications.Entities;
using ClassPilot.Api.Features.Subscriptions.Entities;
using ClassPilot.Api.Features.Platform.Entities;
using ClassPilot.Api.Features.Imports.Entities;
using ClassPilot.Api.Features.SchedulingJobs.Entities;
using ClassPilot.Api.Features.Substitutions.Entities;
using ClassPilot.Api.Features.Media.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<AuthRefreshSession> AuthRefreshSessions => Set<AuthRefreshSession>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<School> Schools => Set<School>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<SchoolMembership> SchoolMemberships => Set<SchoolMembership>();

    public DbSet<MembershipRole> MembershipRoles => Set<MembershipRole>();

    public DbSet<SchoolInvitation> SchoolInvitations => Set<SchoolInvitation>();

    public DbSet<SchoolYear> SchoolYears => Set<SchoolYear>();

    public DbSet<AcademicTerm> AcademicTerms => Set<AcademicTerm>();

    public DbSet<SchoolCalendarPolicyVersion> SchoolCalendarPolicyVersions => Set<SchoolCalendarPolicyVersion>();

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Subject> Subjects => Set<Subject>();

    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<Section> Sections => Set<Section>();

    public DbSet<Teacher> Teachers => Set<Teacher>();

    public DbSet<TeacherSpecialization> TeacherSpecializations => Set<TeacherSpecialization>();

    public DbSet<LearningGroup> LearningGroups => Set<LearningGroup>();

    public DbSet<GradeLevel> GradeLevels => Set<GradeLevel>();

    public DbSet<Curriculum> Curricula => Set<Curriculum>();

    public DbSet<CurriculumVersion> CurriculumVersions => Set<CurriculumVersion>();

    public DbSet<CurriculumRequirement> CurriculumRequirements => Set<CurriculumRequirement>();

    public DbSet<LearningGroupSection> LearningGroupSections => Set<LearningGroupSection>();

    public DbSet<ScheduleShift> ScheduleShifts => Set<ScheduleShift>();

    public DbSet<ScheduleTimeSlot> ScheduleTimeSlots => Set<ScheduleTimeSlot>();

    public DbSet<SectionShiftAssignment> SectionShiftAssignments => Set<SectionShiftAssignment>();

    public DbSet<TeacherAvailabilityWindow> TeacherAvailabilityWindows => Set<TeacherAvailabilityWindow>();

    public DbSet<TeachingAssignment> TeachingAssignments => Set<TeachingAssignment>();

    public DbSet<WorkloadPolicyVersion> WorkloadPolicyVersions => Set<WorkloadPolicyVersion>();

    public DbSet<SchedulingPolicyProfile> SchedulingPolicyProfiles => Set<SchedulingPolicyProfile>();

    public DbSet<AcademicTermPolicyProfile> AcademicTermPolicyProfiles => Set<AcademicTermPolicyProfile>();

    public DbSet<ScheduleVersion> ScheduleVersions => Set<ScheduleVersion>();

    public DbSet<ScheduleEntry> ScheduleEntries => Set<ScheduleEntry>();
    public DbSet<ScheduleResourceBooking> ScheduleResourceBookings => Set<ScheduleResourceBooking>();

    public DbSet<ScheduleReview> ScheduleReviews => Set<ScheduleReview>();

    public DbSet<ScheduleEditOperation> ScheduleEditOperations => Set<ScheduleEditOperation>();

    public DbSet<ScheduleChangeEvent> ScheduleChangeEvents => Set<ScheduleChangeEvent>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();

    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();

    public DbSet<SubscriptionPlanEntitlement> SubscriptionPlanEntitlements => Set<SubscriptionPlanEntitlement>();

    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    public DbSet<SubscriptionEntitlement> SubscriptionEntitlements => Set<SubscriptionEntitlement>();

    public DbSet<BillingRequest> BillingRequests => Set<BillingRequest>();

    public DbSet<PlatformAdministrator> PlatformAdministrators => Set<PlatformAdministrator>();

    public DbSet<PlatformAuditLog> PlatformAuditLogs => Set<PlatformAuditLog>();

    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();

    public DbSet<ImportError> ImportErrors => Set<ImportError>();

    public DbSet<ScheduleGenerationJob> ScheduleGenerationJobs => Set<ScheduleGenerationJob>();
    public DbSet<TeacherAbsence> TeacherAbsences => Set<TeacherAbsence>();
    public DbSet<ScheduleException> ScheduleExceptions => Set<ScheduleException>();
    public DbSet<SubstitutionAssignment> SubstitutionAssignments => Set<SubstitutionAssignment>();

    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
