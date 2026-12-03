using MDMS.Application.DTOs.Notifications;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;

namespace MDMS.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;

    public NotificationService(
        INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<NotificationDto?> GetByIdAsync(Guid id)
    {
        var notification = await _notificationRepository.GetByIdAsync(id);

        return notification is null ? null : MapToDto(notification);
    }

    public async Task<IEnumerable<NotificationDto>> GetAllAsync()
    {
        var notifications = await _notificationRepository.GetAllAsync();

        return notifications.Select(MapToDto);
    }

    public async Task<IEnumerable<NotificationDto>> GetByUserIdAsync(Guid userId)
    {
        var notifications =
            await _notificationRepository.GetByUserIdAsync(userId);

        return notifications.Select(MapToDto);
    }

    public async Task<IEnumerable<NotificationDto>> GetUnreadByUserIdAsync(
        Guid userId)
    {
        var notifications =
            await _notificationRepository.GetUnreadByUserIdAsync(userId);

        return notifications.Select(MapToDto);
    }

    private static NotificationDto MapToDto(Notification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            UserId = notification.UserId,
            Title = notification.Title,
            Message = notification.Message,
            Type = notification.Type,
            IsRead = notification.IsRead
        };
    }
}