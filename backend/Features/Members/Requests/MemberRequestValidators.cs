using FluentValidation;

namespace ClassPilot.Api.Features.Members.Requests;

public sealed class UpdateSchoolMemberRequestValidator : AbstractValidator<UpdateSchoolMemberRequest>
{
    private static readonly string[] AllowedRoles =
    [
        "school_administrator", "principal", "school_scheduler", "department_head", "teacher", "viewer"
    ];

    public UpdateSchoolMemberRequestValidator()
    {
        RuleFor(request => request.RoleCodes).NotEmpty().Must(roles => roles.Length <= 6);
        RuleForEach(request => request.RoleCodes)
            .Must(role => AllowedRoles.Contains(role, StringComparer.Ordinal))
            .WithMessage("One or more roles are not available for school members.");
        RuleFor(request => request.Status)
            .Must(status => status is "active" or "suspended")
            .WithMessage("Status must be active or suspended.");
    }
}

public sealed class InviteSchoolMemberRequestValidator : AbstractValidator<InviteSchoolMemberRequest>
{
    private static readonly string[] AllowedRoles =
    [
        "school_administrator", "principal", "school_scheduler", "department_head", "teacher", "viewer"
    ];

    public InviteSchoolMemberRequestValidator()
    {
        RuleFor(request => request.Email).EmailAddress().MaximumLength(320);
        RuleFor(request => request.RoleCode)
            .Must(role => AllowedRoles.Contains(role, StringComparer.Ordinal))
            .WithMessage("The selected role is not available for school invitations.");
        RuleFor(request => request.ExpiresInDays).InclusiveBetween(1, 30);
    }
}

public sealed class ClaimSchoolInvitationRequestValidator : AbstractValidator<ClaimSchoolInvitationRequest>
{
    public ClaimSchoolInvitationRequestValidator()
    {
        RuleFor(request => request.ClaimCode)
            .NotEmpty()
            .Length(48)
            .Matches("^[a-fA-F0-9]+$")
            .WithMessage("The invitation code is invalid.");
    }
}
