using MDMS.API.Extensions;
using MDMS.Application.DTOs.Notifications;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(
        INotificationService notificationService,
        ICurrentUserService currentUser)
    {
        _notificationService = notificationService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
        {
            var notifications = await _notificationService.GetAllAsync();
            return Ok(notifications);
        }

        if (_currentUser.UserId is not Guid userId)
            return Forbid();

        var ownNotifications = await _notificationService.GetByUserIdAsync(userId);
        return Ok(ownNotifications);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var notification = await _notificationService.GetByIdAsync(id);
        if (notification is null)
            return NotFound();

        if (!_currentUser.IsEnterpriseAdmin && _currentUser.UserId != notification.UserId)
            return Forbid();

        return Ok(notification);
    }

    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetByUser(Guid userId)
    {
        if (!_currentUser.IsEnterpriseAdmin && _currentUser.UserId != userId)
            return Forbid();

        var notifications =
            await _notificationService.GetByUserIdAsync(userId);

        return Ok(notifications);
    }

    [HttpGet("user/{userId:guid}/unread")]
    public async Task<IActionResult> GetUnreadByUser(Guid userId)
    {
        if (!_currentUser.IsEnterpriseAdmin && _currentUser.UserId != userId)
            return Forbid();

        var notifications =
            await _notificationService.GetUnreadByUserIdAsync(userId);

        return Ok(notifications);
    }

    [HttpGet("me/unread-count")]
    public async Task<IActionResult> GetMyUnreadCount()
    {
        if (_currentUser.UserId is not Guid userId)
            return Unauthorized();

        var unreadCount = await _notificationService.GetUnreadCountAsync(userId);
        return Ok(new { unreadCount });
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _notificationService.MarkAsReadAsync(
            id,
            _currentUser.UserId,
            actorRole);

        return this.ToActionResult(result);
    }

    [HttpPatch("me/read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        if (_currentUser.UserId is not Guid userId)
            return Unauthorized();

        var updatedCount = await _notificationService.MarkAllAsReadAsync(userId);
        return Ok(new { markedAsRead = updatedCount });
    }

    [HttpGet("me/preferences")]
    public async Task<IActionResult> GetMyPreferences()
    {
        if (_currentUser.UserId is not Guid userId)
            return Unauthorized();

        return Ok(await _notificationService.GetPreferencesAsync(userId));
    }

    [HttpPut("me/preferences")]
    public async Task<IActionResult> UpdateMyPreferences(
        [FromBody] UpdateNotificationPreferenceRequest request)
    {
        if (_currentUser.UserId is not Guid userId)
            return Unauthorized();

        var updated = await _notificationService.UpdatePreferencesAsync(userId, request);
        return Ok(updated);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPost]
    public async Task<IActionResult> Send([FromBody] SendNotificationRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _notificationService.CreateAndDispatchAsync(
            request,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }
}