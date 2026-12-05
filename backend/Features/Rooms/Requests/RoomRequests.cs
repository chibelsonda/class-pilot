using FluentValidation;

namespace ClassPilot.Api.Features.Rooms.Requests;

public sealed record SaveRoomRequest(
    string Code,
    string Name,
    string RoomType,
    int Capacity);

public sealed class SaveRoomRequestValidator : AbstractValidator<SaveRoomRequest>
{
    public SaveRoomRequestValidator()
    {
        RuleFor(request => request.Code).NotEmpty().MaximumLength(40);
        RuleFor(request => request.Name).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(request => request.RoomType).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(request => request.Capacity).GreaterThan(0).LessThanOrEqualTo(1000);
    }
}
