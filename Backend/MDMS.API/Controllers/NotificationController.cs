using MDMS.Application.Interfaces;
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
}