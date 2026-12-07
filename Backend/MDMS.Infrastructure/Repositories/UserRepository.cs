using MDMS.Application.Common;
using MDMS.Application.DTOs.Users;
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

    public async Task<PagedResult<User>> GetPagedAsync(UserQueryRequest query)
    {
        IQueryable<User> q = _context.DomainUsers
            .Include(u => u.Zone)
            .AsNoTracking();

        if (query.ZoneId.HasValue)
            q = q.Where(u => u.ZoneId == query.ZoneId.Value);

        if (query.Role.HasValue)
            q = q.Where(u => u.Role == query.Role.Value);

        if (query.Status.HasValue)
            q = q.Where(u => u.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            q = q.Where(u =>
                EF.Functions.ILike(u.FullName, pattern) ||
                EF.Functions.ILike(u.Email, pattern) ||
                EF.Functions.ILike(u.Phone, pattern) ||
                (u.Zone != null && EF.Functions.ILike(u.Zone.Name, pattern)));
        }

        q = (query.SortBy?.Trim().ToLowerInvariant(), query.IsDescending) switch
        {
            ("email", false) => q.OrderBy(u => u.Email),
            ("email", true) => q.OrderByDescending(u => u.Email),
            ("role", false) => q.OrderBy(u => u.Role).ThenBy(u => u.FullName),
            ("role", true) => q.OrderByDescending(u => u.Role).ThenBy(u => u.FullName),
            ("status", false) => q.OrderBy(u => u.Status).ThenBy(u => u.FullName),
            ("status", true) => q.OrderByDescending(u => u.Status).ThenBy(u => u.FullName),
            ("zonename", false) => q.OrderBy(u => u.Zone != null ? u.Zone.Name : string.Empty).ThenBy(u => u.FullName),
            ("zonename", true) => q.OrderByDescending(u => u.Zone != null ? u.Zone.Name : string.Empty).ThenBy(u => u.FullName),
            ("createdat", false) => q.OrderBy(u => u.CreatedAt),
            ("createdat", true) => q.OrderByDescending(u => u.CreatedAt),
            (_, true) => q.OrderByDescending(u => u.FullName),
            _ => q.OrderBy(u => u.FullName)
        };

        var page = query.NormalizedPage;
        var pageSize = query.NormalizedPageSize;
        var (items, totalCount) = await q.ToPagedListAsync(page, pageSize);

        return PagedResult<User>.Create(items, totalCount, page, pageSize);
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