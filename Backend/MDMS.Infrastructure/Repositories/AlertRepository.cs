using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class AlertRepository : IAlertRepository
{
    private readonly ApplicationDbContext _context;

    public AlertRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Alert?> GetByIdAsync(Guid id)
    {
        return await _context.Alerts
            .Include(a => a.Zone)
            .Include(a => a.Meter)
            .Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<IEnumerable<Alert>> GetAllAsync()
    {
        return await _context.Alerts
            .Include(a => a.Zone)
            .Include(a => a.Meter)
            .Include(a => a.Customer)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<PagedResult<Alert>> GetPagedAsync(AlertQueryRequest query)
    {
        IQueryable<Alert> q = _context.Alerts
            .Include(a => a.Zone)
            .Include(a => a.Meter)
            .Include(a => a.Customer)
            .AsNoTracking();

        if (query.ZoneId.HasValue)
            q = q.Where(a => a.ZoneId == query.ZoneId.Value);

        if (query.CustomerId.HasValue)
            q = q.Where(a => a.CustomerId == query.CustomerId.Value);

        if (query.MeterId.HasValue)
            q = q.Where(a => a.MeterId == query.MeterId.Value);

        if (query.Type.HasValue)
            q = q.Where(a => a.Type == query.Type.Value);

        if (query.Severity.HasValue)
            q = q.Where(a => a.Severity == query.Severity.Value);

        if (query.Status.HasValue)
            q = q.Where(a => a.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            q = q.Where(a =>
                EF.Functions.ILike(a.Zone.Name, pattern) ||
                (a.Meter != null && EF.Functions.ILike(a.Meter.MeterNumber, pattern)) ||
                (a.Customer != null && EF.Functions.ILike(a.Customer.FullName, pattern)));
        }

        var sortKey = query.SortBy?.Trim().ToLowerInvariant();
        var desc = string.IsNullOrWhiteSpace(sortKey)
            ? !string.Equals(query.SortDirection?.Trim(), "asc", StringComparison.OrdinalIgnoreCase)
            : query.IsDescending;

        q = (sortKey, desc) switch
        {
            ("severity", false) => q.OrderBy(a => a.Severity).ThenByDescending(a => a.CreatedAt),
            ("severity", true) => q.OrderByDescending(a => a.Severity).ThenByDescending(a => a.CreatedAt),
            ("status", false) => q.OrderBy(a => a.Status).ThenByDescending(a => a.CreatedAt),
            ("status", true) => q.OrderByDescending(a => a.Status).ThenByDescending(a => a.CreatedAt),
            ("type", false) => q.OrderBy(a => a.Type).ThenByDescending(a => a.CreatedAt),
            ("type", true) => q.OrderByDescending(a => a.Type).ThenByDescending(a => a.CreatedAt),
            ("zonename", false) => q.OrderBy(a => a.Zone.Name).ThenByDescending(a => a.CreatedAt),
            ("zonename", true) => q.OrderByDescending(a => a.Zone.Name).ThenByDescending(a => a.CreatedAt),
            (_, false) => q.OrderBy(a => a.CreatedAt),
            _ => q.OrderByDescending(a => a.CreatedAt)
        };

        var page = query.NormalizedPage;
        var pageSize = query.NormalizedPageSize;
        var (items, totalCount) = await q.ToPagedListAsync(page, pageSize);

        return PagedResult<Alert>.Create(items, totalCount, page, pageSize);
    }

    public async Task<IEnumerable<Alert>> GetByZoneIdAsync(Guid zoneId)
    {
        return await _context.Alerts
            .Include(a => a.Zone)
            .Include(a => a.Meter)
            .Include(a => a.Customer)
            .Where(a => a.ZoneId == zoneId)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Alert>> GetByCustomerIdAsync(Guid customerId)
    {
        return await _context.Alerts
            .Include(a => a.Zone)
            .Include(a => a.Meter)
            .Include(a => a.Customer)
            .Where(a => a.CustomerId == customerId)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Alert>> GetByStatusAsync(AlertStatus status)
    {
        return await _context.Alerts
            .Include(a => a.Zone)
            .Include(a => a.Meter)
            .Include(a => a.Customer)
            .Where(a => a.Status == status)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Alert>> GetBySeverityAsync(AlertSeverity severity)
    {
        return await _context.Alerts
            .Include(a => a.Zone)
            .Include(a => a.Meter)
            .Include(a => a.Customer)
            .Where(a => a.Severity == severity)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<bool> ExistsHighConsumptionAlertAsync(
        Guid meterId,
        DateTime periodStartUtc,
        DateTime periodEndUtc)
    {
        return await _context.Alerts.AnyAsync(a =>
            a.MeterId == meterId &&
            a.Type == AlertType.HighConsumption &&
            (a.Status != AlertStatus.Resolved ||
             (a.CreatedAt >= periodStartUtc && a.CreatedAt < periodEndUtc)));
    }

    public async Task AddAsync(Alert alert)
    {
        await _context.Alerts.AddAsync(alert);
        await _context.SaveChangesAsync();
    }
}