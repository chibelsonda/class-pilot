using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Subscriptions.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Subscriptions.Persistence;

public sealed class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.ToTable("subscription_plans", "app", table =>
        {
            table.HasCheckConstraint("ck_subscription_plans_code", "code ~ '^[a-z][a-z0-9_]*$'");
            table.HasCheckConstraint("ck_subscription_plans_name", "length(trim(name)) BETWEEN 2 AND 80");
            table.HasCheckConstraint("ck_subscription_plans_currency", "currency ~ '^[A-Z]{3}$'");
            table.HasCheckConstraint("ck_subscription_plans_monthly_price", "monthly_price_minor IS NULL OR monthly_price_minor >= 0");
            table.HasCheckConstraint("ck_subscription_plans_annual_price", "annual_price_minor IS NULL OR annual_price_minor >= 0");
            table.HasCheckConstraint("ck_subscription_plans_trial_days", "trial_days BETWEEN 0 AND 90");
        });
        builder.HasKey(plan => plan.Id);
        builder.Property(plan => plan.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(plan => plan.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(plan => plan.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
        builder.Property(plan => plan.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
        builder.Property(plan => plan.Description).HasColumnName("description");
        builder.Property(plan => plan.Currency).HasColumnName("currency").HasMaxLength(3).HasDefaultValue("PHP");
        builder.Property(plan => plan.MonthlyPriceMinor).HasColumnName("monthly_price_minor");
        builder.Property(plan => plan.AnnualPriceMinor).HasColumnName("annual_price_minor");
        builder.Property(plan => plan.TrialDays).HasColumnName("trial_days").HasDefaultValue((short)0);
        builder.Property(plan => plan.IsDefaultTrial).HasColumnName("is_default_trial").HasDefaultValue(false);
        builder.Property(plan => plan.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(plan => plan.SortOrder).HasColumnName("sort_order").HasDefaultValue((short)0);
        builder.Property(plan => plan.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(plan => plan.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(plan => plan.Uuid).IsUnique();
        builder.HasIndex(plan => plan.Code).IsUnique();
        builder.HasIndex(plan => plan.IsDefaultTrial).IsUnique().HasFilter("is_default_trial AND is_active");
    }
}

public sealed class SubscriptionPlanEntitlementConfiguration : IEntityTypeConfiguration<SubscriptionPlanEntitlement>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlanEntitlement> builder)
    {
        builder.ToTable("subscription_plan_entitlements", "app", table =>
        {
            table.HasCheckConstraint("ck_subscription_plan_entitlements_key", "entitlement_key ~ '^[a-z][a-z0-9_]*$'");
            table.HasCheckConstraint("ck_subscription_plan_entitlements_limit", "limit_value IS NULL OR limit_value >= 0");
        });
        builder.HasKey(entitlement => new { entitlement.PlanId, entitlement.EntitlementKey });
        builder.Property(entitlement => entitlement.PlanId).HasColumnName("plan_id");
        builder.Property(entitlement => entitlement.EntitlementKey).HasColumnName("entitlement_key").HasMaxLength(100);
        builder.Property(entitlement => entitlement.Enabled).HasColumnName("enabled").HasDefaultValue(true);
        builder.Property(entitlement => entitlement.LimitValue).HasColumnName("limit_value");
        builder.Property(entitlement => entitlement.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(entitlement => entitlement.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasOne(entitlement => entitlement.Plan).WithMany(plan => plan.Entitlements)
            .HasForeignKey(entitlement => entitlement.PlanId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions", "app", table =>
        {
            table.HasCheckConstraint("ck_subscriptions_provider_code", "provider_code ~ '^[a-z][a-z0-9_]*$'");
            table.HasCheckConstraint("ck_subscriptions_trial_ends", "trial_ends_at IS NULL OR trial_ends_at > starts_at");
            table.HasCheckConstraint("ck_subscriptions_period_ends", "current_period_ends_at IS NULL OR current_period_ends_at > starts_at");
            table.HasCheckConstraint("ck_subscriptions_grace_ends", "grace_ends_at IS NULL OR current_period_ends_at IS NOT NULL");
        });
        builder.HasKey(subscription => subscription.Id);
        builder.Property(subscription => subscription.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(subscription => subscription.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(subscription => subscription.SchoolId).HasColumnName("school_id");
        builder.Property(subscription => subscription.PlanId).HasColumnName("plan_id");
        builder.Property(subscription => subscription.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
        builder.Property(subscription => subscription.BillingInterval).HasColumnName("billing_interval").HasMaxLength(20).HasDefaultValue("monthly");
        builder.Property(subscription => subscription.StartsAt).HasColumnName("starts_at").HasDefaultValueSql("now()");
        builder.Property(subscription => subscription.TrialEndsAt).HasColumnName("trial_ends_at");
        builder.Property(subscription => subscription.CurrentPeriodEndsAt).HasColumnName("current_period_ends_at");
        builder.Property(subscription => subscription.GraceEndsAt).HasColumnName("grace_ends_at");
        builder.Property(subscription => subscription.ProviderCode).HasColumnName("provider_code").HasMaxLength(100).HasDefaultValue("manual");
        builder.Property(subscription => subscription.ExternalReference).HasColumnName("external_reference");
        builder.Property(subscription => subscription.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(subscription => subscription.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(subscription => subscription.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(subscription => subscription.CanceledAt).HasColumnName("canceled_at");
        builder.HasIndex(subscription => subscription.Uuid).IsUnique();
        builder.HasIndex(subscription => subscription.SchoolId).HasFilter("status IN ('trialing', 'active', 'grace_period')").IsUnique();
        builder.HasIndex(subscription => new { subscription.SchoolId, subscription.CreatedAt });
        builder.HasOne<School>().WithMany().HasForeignKey(subscription => subscription.SchoolId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(subscription => subscription.Plan).WithMany().HasForeignKey(subscription => subscription.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(subscription => subscription.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class SubscriptionEntitlementConfiguration : IEntityTypeConfiguration<SubscriptionEntitlement>
{
    public void Configure(EntityTypeBuilder<SubscriptionEntitlement> builder)
    {
        builder.ToTable("subscription_entitlements", "app", table =>
        {
            table.HasCheckConstraint("ck_subscription_entitlements_limit", "limit_value IS NULL OR limit_value >= 0");
            table.HasCheckConstraint("ck_subscription_entitlements_value", "enabled IS NOT NULL OR limit_value IS NOT NULL");
        });
        builder.HasKey(entitlement => new { entitlement.SubscriptionId, entitlement.EntitlementKey });
        builder.Property(entitlement => entitlement.SubscriptionId).HasColumnName("subscription_id");
        builder.Property(entitlement => entitlement.EntitlementKey).HasColumnName("entitlement_key").HasMaxLength(100);
        builder.Property(entitlement => entitlement.Enabled).HasColumnName("enabled");
        builder.Property(entitlement => entitlement.LimitValue).HasColumnName("limit_value");
        builder.Property(entitlement => entitlement.Reason).HasColumnName("reason");
        builder.Property(entitlement => entitlement.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(entitlement => entitlement.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasOne(entitlement => entitlement.Subscription).WithMany(subscription => subscription.Entitlements)
            .HasForeignKey(entitlement => entitlement.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class BillingRequestConfiguration : IEntityTypeConfiguration<BillingRequest>
{
    public void Configure(EntityTypeBuilder<BillingRequest> builder)
    {
        builder.ToTable("billing_requests", "app", table =>
        {
            table.HasCheckConstraint("ck_billing_requests_notes", "notes IS NULL OR length(notes) <= 1000");
            table.HasCheckConstraint("ck_billing_requests_review_notes", "review_notes IS NULL OR length(review_notes) <= 1000");
        });
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(request => request.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(request => request.SchoolId).HasColumnName("school_id");
        builder.Property(request => request.RequestedPlanId).HasColumnName("requested_plan_id");
        builder.Property(request => request.RequestedInterval).HasColumnName("requested_interval").HasMaxLength(20).IsRequired();
        builder.Property(request => request.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue("pending");
        builder.Property(request => request.Notes).HasColumnName("notes");
        builder.Property(request => request.RequestedByUserId).HasColumnName("requested_by_user_id");
        builder.Property(request => request.ReviewedByUserId).HasColumnName("reviewed_by_user_id");
        builder.Property(request => request.ReviewedAt).HasColumnName("reviewed_at");
        builder.Property(request => request.ReviewNotes).HasColumnName("review_notes");
        builder.Property(request => request.ExternalReference).HasColumnName("external_reference");
        builder.Property(request => request.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(request => request.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(request => request.Uuid).IsUnique();
        builder.HasIndex(request => request.SchoolId).HasFilter("status = 'pending'").IsUnique();
        builder.HasIndex(request => new { request.SchoolId, request.CreatedAt });
        builder.HasOne(request => request.School).WithMany().HasForeignKey(request => request.SchoolId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(request => request.RequestedPlan).WithMany().HasForeignKey(request => request.RequestedPlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(request => request.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(request => request.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}
