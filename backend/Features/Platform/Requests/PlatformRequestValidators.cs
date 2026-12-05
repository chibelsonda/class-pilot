using FluentValidation;

namespace ClassPilot.Api.Features.Platform.Requests;

public sealed class UpdatePlatformSchoolStatusRequestValidator
    : AbstractValidator<UpdatePlatformSchoolStatusRequest>
{
    public UpdatePlatformSchoolStatusRequestValidator() =>
        RuleFor(request => request.Status)
            .Must(status => status is "active" or "suspended")
            .WithMessage("Status must be active or suspended.");
}

public sealed class ReviewPlatformBillingRequestValidator
    : AbstractValidator<ReviewPlatformBillingRequest>
{
    public ReviewPlatformBillingRequestValidator()
    {
        RuleFor(request => request.Decision)
            .Must(decision => decision is "approved" or "rejected")
            .WithMessage("Decision must be approved or rejected.");
        RuleFor(request => request.GraceDays).InclusiveBetween(0, 30);
        RuleFor(request => request.ExternalReference).MaximumLength(200);
        RuleFor(request => request.ReviewNotes).MaximumLength(1000);
        When(request => request.Decision == "approved", () =>
            RuleFor(request => request.PeriodEndsAt)
                .NotNull()
                .Must(value => value > DateTimeOffset.UtcNow)
                .WithMessage("Period end must be in the future."));
    }
}

public sealed class SavePlatformSubscriptionPlanRequestValidator
    : AbstractValidator<SavePlatformSubscriptionPlanRequest>
{
    public SavePlatformSubscriptionPlanRequestValidator()
    {
        RuleFor(request => request.Code)
            .Matches("^[a-z][a-z0-9_]*$")
            .WithMessage("Code must use lowercase letters, numbers, or underscores.");
        RuleFor(request => request.Name).Length(2, 80);
        RuleFor(request => request.Description).MaximumLength(500);
        RuleFor(request => request.Currency)
            .Matches("^[A-Z]{3}$")
            .WithMessage("Currency must be a three-letter uppercase code.");
        RuleFor(request => request.MonthlyPriceMinor).GreaterThanOrEqualTo(0);
        RuleFor(request => request.AnnualPriceMinor).GreaterThanOrEqualTo(0);
        RuleFor(request => request.TrialDays).InclusiveBetween(0, 90);
        RuleFor(request => request.Entitlements)
            .Must(value => value.ValueKind == System.Text.Json.JsonValueKind.Object)
            .WithMessage("Entitlements must be an object.");
    }
}

public sealed class ReviewPlatformCurriculumRequestValidator
    : AbstractValidator<ReviewPlatformCurriculumRequest>
{
    public ReviewPlatformCurriculumRequestValidator()
    {
        RuleFor(request => request.Decision)
            .Must(decision => decision is "approved" or "rejected")
            .WithMessage("Decision must be approved or rejected.");
        RuleFor(request => request.ReviewNotes).Length(10, 1000);
    }
}
