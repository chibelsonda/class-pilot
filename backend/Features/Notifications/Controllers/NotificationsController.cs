using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Features.Notifications.Requests;
using ClassPilot.Api.Features.Notifications.Responses;
using ClassPilot.Api.Features.Notifications.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Notifications.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class NotificationsController(NotificationsService notificationsService)
    : BaseApiController
{
    [HttpGet("notifications")]
    public async Task<IActionResult> GetCenter(
        Guid schoolUuid,
        [FromQuery] int limit = 20,
        [FromQuery(Name = "unread_only")] bool unreadOnly = false,
        CancellationToken cancellationToken = default) =>
        OkResponse(await notificationsService.GetCenterAsync(
            RequireAuthenticatedUser(), schoolUuid, Math.Clamp(limit, 1, 50), unreadOnly, cancellationToken));

    [HttpPost("notifications/read")]
    public async Task<IActionResult> MarkRead(
        Guid schoolUuid,
        [FromBody] MarkNotificationsReadRequest request,
        CancellationToken cancellationToken = default) =>
        OkResponse(await notificationsService.MarkReadAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));

    [HttpGet("notification-preferences")]
    public async Task<IActionResult> GetPreferences(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await notificationsService.GetPreferencesAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPut("notification-preferences")]
    public async Task<IActionResult> SavePreferences(
        Guid schoolUuid,
        [FromBody] SaveNotificationPreferencesRequest request,
        CancellationToken cancellationToken = default) =>
        OkResponse(await notificationsService.SavePreferencesAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
}
