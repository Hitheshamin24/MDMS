using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly ApplicationDbContext _context;

    public NotificationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Notification?> GetByIdAsync(Guid id)
    {
        return await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == id);
    }

    public async Task<IEnumerable<Notification>> GetAllAsync()
    {
        return await _context.Notifications
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Notification>> GetUnreadByUserIdAsync(Guid userId)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public Task<int> GetUnreadCountByUserIdAsync(Guid userId)
    {
        return _context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
    }

    public async Task AddAsync(Notification notification)
    {
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Notification notification)
    {
        notification.UpdatedAt = DateTime.UtcNow;
        if (_context.Entry(notification).State == EntityState.Detached)
            _context.Notifications.Update(notification);

        await _context.SaveChangesAsync();
    }

    public async Task<int> MarkAllAsReadAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        return await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.UpdatedAt, now));
    }

    public async Task<UserNotificationPreference?> GetPreferenceByUserIdAsync(Guid userId)
    {
        return await _context.UserNotificationPreferences
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId);
    }

    public async Task<UserNotificationPreference> UpsertPreferenceAsync(
        Guid userId,
        bool emailEnabled,
        bool smsEnabled)
    {
        var existing = await _context.UserNotificationPreferences
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (existing is null)
        {
            existing = new UserNotificationPreference
            {
                UserId = userId,
                EmailEnabled = emailEnabled,
                SmsEnabled = smsEnabled
            };
            _context.UserNotificationPreferences.Add(existing);
        }
        else
        {
            existing.EmailEnabled = emailEnabled;
            existing.SmsEnabled = smsEnabled;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return existing;
    }
}