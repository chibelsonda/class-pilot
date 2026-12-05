using FluentValidation;

namespace ClassPilot.Api.Features.Subscriptions.Requests;

public sealed record RequestSubscriptionChangeRequest(
    Guid PlanUuid, string BillingInterval, string Notes);

public sealed class RequestSubscriptionChangeRequestValidator
    : AbstractValidator<RequestSubscriptionChangeRequest>
{
    private static readonly string[] Intervals = ["monthly", "annual"];

    public RequestSubscriptionChangeRequestValidator()
    {
        RuleFor(request => request.PlanUuid).NotEmpty();
        RuleFor(request => request.BillingInterval).Must(value => Intervals.Contains(value))
            .WithMessage("Billing interval is invalid.");
        RuleFor(request => request.Notes).MaximumLength(1_000);
    }
}
