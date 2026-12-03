using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id);

    Task<IEnumerable<Notification>> GetAllAsync();

    Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId);

    Task<IEnumerable<Notification>> GetUnreadByUserIdAsync(Guid userId);
}