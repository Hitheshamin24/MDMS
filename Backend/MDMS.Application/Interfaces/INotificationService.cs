using MDMS.Application.DTOs.Notifications;

namespace MDMS.Application.Interfaces;

public interface INotificationService
{
    Task<NotificationDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<NotificationDto>> GetAllAsync();

    Task<IEnumerable<NotificationDto>> GetByUserIdAsync(Guid userId);

    Task<IEnumerable<NotificationDto>> GetUnreadByUserIdAsync(Guid userId);
}