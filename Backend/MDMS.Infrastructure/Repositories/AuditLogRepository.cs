using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _context;

    public AuditLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AuditLog?> GetByIdAsync(Guid id)
    {
        return await _context.AuditLogs
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<IEnumerable<AuditLog>> GetAllAsync()
    {
        return await _context.AuditLogs
            .Include(a => a.User)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId)
    {
        return await _context.AuditLogs
            .Include(a => a.User)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetByZoneIdAsync(Guid zoneId)
    {
        return await _context.AuditLogs
            .Include(a => a.User)
            .Where(a => a.User != null && a.User.ZoneId == zoneId)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate)
    {
        var (utcStart, utcEnd) = NormalizeUtcRange(startDate, endDate);

        return await _context.AuditLogs
            .Include(a => a.User)
            .Where(a => a.CreatedAt >= utcStart &&
                        a.CreatedAt <= utcEnd)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetByZoneIdAndDateRangeAsync(
        Guid zoneId,
        DateTime startDate,
        DateTime endDate)
    {
        var (utcStart, utcEnd) = NormalizeUtcRange(startDate, endDate);

        return await _context.AuditLogs
            .Include(a => a.User)
            .Where(a => a.User != null &&
                        a.User.ZoneId == zoneId &&
                        a.CreatedAt >= utcStart &&
                        a.CreatedAt <= utcEnd)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task AddAsync(AuditLog log)
    {
        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    private static (DateTime StartUtc, DateTime EndUtc) NormalizeUtcRange(
        DateTime startDate,
        DateTime endDate)
    {
        return (
            DateTime.SpecifyKind(startDate, DateTimeKind.Utc),
            DateTime.SpecifyKind(endDate, DateTimeKind.Utc)
        );
    }
}