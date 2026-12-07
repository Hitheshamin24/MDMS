using MDMS.Application.Common;
using MDMS.Application.DTOs.AuditLogs;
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

    public async Task<PagedResult<AuditLog>> GetPagedAsync(AuditLogQueryRequest query)
    {
        IQueryable<AuditLog> q = _context.AuditLogs
            .Include(a => a.User)
            .AsNoTracking();

        if (query.ZoneId.HasValue)
            q = q.Where(a => a.User != null && a.User.ZoneId == query.ZoneId.Value);

        if (query.UserId.HasValue)
            q = q.Where(a => a.UserId == query.UserId.Value);

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim();
            q = q.Where(a => EF.Functions.ILike(a.Action, action));
        }

        if (!string.IsNullOrWhiteSpace(query.Resource))
        {
            var resource = query.Resource.Trim();
            q = q.Where(a => EF.Functions.ILike(a.Resource, resource));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            q = q.Where(a => EF.Functions.ILike(a.Status, status));
        }

        if (query.StartDate.HasValue)
        {
            var startUtc = DateTime.SpecifyKind(query.StartDate.Value, DateTimeKind.Utc);
            q = q.Where(a => a.CreatedAt >= startUtc);
        }

        if (query.EndDate.HasValue)
        {
            var endUtc = DateTime.SpecifyKind(query.EndDate.Value, DateTimeKind.Utc);
            q = q.Where(a => a.CreatedAt <= endUtc);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            q = q.Where(a =>
                EF.Functions.ILike(a.Action, pattern) ||
                EF.Functions.ILike(a.Resource, pattern) ||
                EF.Functions.ILike(a.Status, pattern) ||
                (a.User != null && (
                    EF.Functions.ILike(a.User.FullName, pattern) ||
                    EF.Functions.ILike(a.User.Email, pattern))));
        }

        var sortKey = query.SortBy?.Trim().ToLowerInvariant();
        var desc = string.IsNullOrWhiteSpace(sortKey)
            ? !string.Equals(query.SortDirection?.Trim(), "asc", StringComparison.OrdinalIgnoreCase)
            : query.IsDescending;

        q = (sortKey, desc) switch
        {
            ("action", false) => q.OrderBy(a => a.Action).ThenByDescending(a => a.CreatedAt),
            ("action", true) => q.OrderByDescending(a => a.Action).ThenByDescending(a => a.CreatedAt),
            ("resource", false) => q.OrderBy(a => a.Resource).ThenByDescending(a => a.CreatedAt),
            ("resource", true) => q.OrderByDescending(a => a.Resource).ThenByDescending(a => a.CreatedAt),
            ("status", false) => q.OrderBy(a => a.Status).ThenByDescending(a => a.CreatedAt),
            ("status", true) => q.OrderByDescending(a => a.Status).ThenByDescending(a => a.CreatedAt),
            ("username", false) => q.OrderBy(a => a.User != null ? a.User.FullName : string.Empty).ThenByDescending(a => a.CreatedAt),
            ("username", true) => q.OrderByDescending(a => a.User != null ? a.User.FullName : string.Empty).ThenByDescending(a => a.CreatedAt),
            (_, false) => q.OrderBy(a => a.CreatedAt),
            _ => q.OrderByDescending(a => a.CreatedAt)
        };

        var page = query.NormalizedPage;
        var pageSize = query.NormalizedPageSize;
        var (items, totalCount) = await q.ToPagedListAsync(page, pageSize);

        return PagedResult<AuditLog>.Create(items, totalCount, page, pageSize);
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