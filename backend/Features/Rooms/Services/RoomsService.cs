using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Rooms.Entities;
using ClassPilot.Api.Features.Rooms.Requests;
using ClassPilot.Api.Features.Rooms.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Rooms.Services;

public sealed class RoomsService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<RoomResponse> SaveAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid? roomUuid,
        SaveRoomRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var room = roomUuid.HasValue
            ? await dbContext.Rooms.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.Uuid == roomUuid.Value, cancellationToken)
            : null;
        if (roomUuid.HasValue && room is null)
        {
            throw new AppException("Room was not found in this school.", System.Net.HttpStatusCode.NotFound);
        }

        room ??= new Room { SchoolId = schoolId };
        room.Code = request.Code.Trim().ToUpperInvariant();
        room.Name = request.Name.Trim();
        room.RoomType = request.RoomType.Trim();
        room.Capacity = request.Capacity;
        if (room.Id == 0) dbContext.Rooms.Add(room);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new RoomResponse(room.Uuid, schoolUuid, room.Code, room.Name, room.RoomType, room.Capacity, room.IsActive);
    }

    public async Task ArchiveAsync(AuthenticatedUser user, Guid schoolUuid, Guid roomUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var room = await dbContext.Rooms.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == roomUuid, cancellationToken)
            ?? throw new AppException("Room was not found in this school.", System.Net.HttpStatusCode.NotFound);
        room.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<RoomResponse>> ListAsync(
        AuthenticatedUser user, Guid schoolUuid, string? search, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var query = dbContext.Rooms.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => EF.Functions.ILike(item.Code, $"%{term}%")
                || EF.Functions.ILike(item.Name, $"%{term}%")
                || EF.Functions.ILike(item.RoomType, $"%{term}%"));
        }
        return await tenant.PageAsync(query.OrderBy(item => item.Code).ThenBy(item => item.Uuid)
            .Select(item => new RoomResponse(item.Uuid, schoolUuid, item.Code, item.Name,
                item.RoomType, item.Capacity, item.IsActive)), page, pageSize, cancellationToken);
    }
}
