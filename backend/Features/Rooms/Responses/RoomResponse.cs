namespace ClassPilot.Api.Features.Rooms.Responses;

public sealed record RoomResponse(
    Guid Uuid,
    Guid SchoolUuid,
    string Code,
    string Name,
    string RoomType,
    int Capacity,
    bool IsActive);
