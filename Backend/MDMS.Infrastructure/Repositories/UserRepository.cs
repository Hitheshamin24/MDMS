using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        return await _context.DomainUsers
            .Include(u => u.Zone)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<IEnumerable<User>> GetAllAsync()
    {
        return await _context.DomainUsers
            .Include(u => u.Zone)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<User>> GetByZoneIdAsync(Guid zoneId)
    {
        return await _context.DomainUsers
            .Include(u => u.Zone)
            .Where(u => u.ZoneId == zoneId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<User>> GetCustomersAsync()
    {
        return await _context.DomainUsers
            .Include(u => u.Zone)
            .Where(u => u.Role == UserRole.Customer)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<User>> GetCustomersByZoneIdAsync(Guid zoneId)
    {
        return await _context.DomainUsers
            .Include(u => u.Zone)
            .Where(u => u.Role == UserRole.Customer && u.ZoneId == zoneId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<bool> ExistsByEmailAsync(string email, Guid? excludeUserId = null)
    {
        var normalized = email.Trim().ToLower();

        return await _context.DomainUsers.AnyAsync(u =>
            u.Email.ToLower() == normalized &&
            (!excludeUserId.HasValue || u.Id != excludeUserId.Value));
    }

    public async Task AddAsync(User user)
    {
        _context.DomainUsers.Add(user);
        _context.UserNotificationPreferences.Add(new UserNotificationPreference
        {
            UserId = user.Id,
            EmailEnabled = true,
            SmsEnabled = true
        });
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(User user)
    {
        user.UpdatedAt = DateTime.UtcNow;
        if (_context.Entry(user).State == EntityState.Detached)
            _context.DomainUsers.Update(user);

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(User user)
    {
        _context.DomainUsers.Remove(user);
        await _context.SaveChangesAsync();
    }
}