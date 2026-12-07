using MDMS.Application.Common;
using MDMS.Application.DTOs.Notifications;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface INotificationService
{
    Task<NotificationDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<NotificationDto>> GetAllAsync();

    Task<IEnumerable<NotificationDto>> GetByUserIdAsync(Guid userId);

    Task<IEnumerable<NotificationDto>> GetUnreadByUserIdAsync(Guid userId);

    Task<int> GetUnreadCountAsync(Guid userId);

    Task<ServiceResult<NotificationDto>> MarkAsReadAsync(Guid id, Guid? actorUserId, UserRole actorRole);

    Task<int> MarkAllAsReadAsync(Guid userId);

    Task<NotificationPreferenceDto> GetPreferencesAsync(Guid userId);

    Task<NotificationPreferenceDto> UpdatePreferencesAsync(
        Guid userId,
        UpdateNotificationPreferenceRequest request);

    Task<ServiceResult<NotificationDto>> CreateAndDispatchAsync(
        SendNotificationRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}