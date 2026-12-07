using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id);

    Task<IEnumerable<Notification>> GetAllAsync();

    Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId);

    Task<IEnumerable<Notification>> GetUnreadByUserIdAsync(Guid userId);

    Task<int> GetUnreadCountByUserIdAsync(Guid userId);

    Task AddAsync(Notification notification);

    Task UpdateAsync(Notification notification);

    Task<int> MarkAllAsReadAsync(Guid userId);

    Task<UserNotificationPreference?> GetPreferenceByUserIdAsync(Guid userId);

    Task<UserNotificationPreference> UpsertPreferenceAsync(Guid userId, bool emailEnabled, bool smsEnabled);
}