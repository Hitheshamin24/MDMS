using MDMS.Application.Common;
using MDMS.Application.DTOs.Meters;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class MeterRepository : IMeterRepository
{
    private readonly ApplicationDbContext _context;

    public MeterRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Meter?> GetByIdAsync(Guid id)
    {
        return await _context.Meters
            .Include(m => m.Customer)
            .Include(m => m.Zone)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<IEnumerable<Meter>> GetAllAsync()
    {
        return await _context.Meters
            .Include(m => m.Customer)
            .Include(m => m.Zone)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<PagedResult<Meter>> GetPagedAsync(MeterQueryRequest query)
    {
        IQueryable<Meter> q = _context.Meters
            .Include(m => m.Customer)
            .Include(m => m.Zone)
            .AsNoTracking();

        if (query.ZoneId.HasValue)
            q = q.Where(m => m.ZoneId == query.ZoneId.Value);

        if (query.CustomerId.HasValue)
            q = q.Where(m => m.CustomerId == query.CustomerId.Value);

        if (query.Status.HasValue)
            q = q.Where(m => m.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.TariffCategory))
        {
            var tariff = query.TariffCategory.Trim();
            q = q.Where(m => EF.Functions.ILike(m.TariffCategory, tariff));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            q = q.Where(m =>
                EF.Functions.ILike(m.MeterNumber, pattern) ||
                EF.Functions.ILike(m.TariffCategory, pattern) ||
                EF.Functions.ILike(m.Customer.FullName, pattern) ||
                EF.Functions.ILike(m.Customer.Email, pattern) ||
                EF.Functions.ILike(m.Zone.Name, pattern));
        }

        q = (query.SortBy?.Trim().ToLowerInvariant(), query.IsDescending) switch
        {
            ("status", false) => q.OrderBy(m => m.Status).ThenBy(m => m.MeterNumber),
            ("status", true) => q.OrderByDescending(m => m.Status).ThenBy(m => m.MeterNumber),
            ("installeddate", false) => q.OrderBy(m => m.InstalledDate).ThenBy(m => m.MeterNumber),
            ("installeddate", true) => q.OrderByDescending(m => m.InstalledDate).ThenBy(m => m.MeterNumber),
            ("tariffcategory", false) => q.OrderBy(m => m.TariffCategory).ThenBy(m => m.MeterNumber),
            ("tariffcategory", true) => q.OrderByDescending(m => m.TariffCategory).ThenBy(m => m.MeterNumber),
            ("customername", false) => q.OrderBy(m => m.Customer.FullName).ThenBy(m => m.MeterNumber),
            ("customername", true) => q.OrderByDescending(m => m.Customer.FullName).ThenBy(m => m.MeterNumber),
            ("zonename", false) => q.OrderBy(m => m.Zone.Name).ThenBy(m => m.MeterNumber),
            ("zonename", true) => q.OrderByDescending(m => m.Zone.Name).ThenBy(m => m.MeterNumber),
            (_, true) => q.OrderByDescending(m => m.MeterNumber),
            _ => q.OrderBy(m => m.MeterNumber)
        };

        var page = query.NormalizedPage;
        var pageSize = query.NormalizedPageSize;
        var (items, totalCount) = await q.ToPagedListAsync(page, pageSize);

        return PagedResult<Meter>.Create(items, totalCount, page, pageSize);
    }

    public async Task<IEnumerable<Meter>> GetByCustomerIdAsync(Guid customerId)
    {
        return await _context.Meters
            .Include(m => m.Customer)
            .Include(m => m.Zone)
            .Where(m => m.CustomerId == customerId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Meter>> GetByZoneIdAsync(Guid zoneId)
    {
        return await _context.Meters
            .Include(m => m.Customer)
            .Include(m => m.Zone)
            .Where(m => m.ZoneId == zoneId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<bool> ExistsByMeterNumberAsync(string meterNumber, Guid? excludeMeterId = null)
    {
        var normalized = meterNumber.Trim().ToLower();

        return await _context.Meters.AnyAsync(m =>
            m.MeterNumber.ToLower() == normalized &&
            (!excludeMeterId.HasValue || m.Id != excludeMeterId.Value));
    }

    public async Task AddAsync(Meter meter)
    {
        _context.Meters.Add(meter);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Meter meter)
    {
        meter.UpdatedAt = DateTime.UtcNow;
        if (_context.Entry(meter).State == EntityState.Detached)
            _context.Meters.Update(meter);

        await _context.SaveChangesAsync();
    }
}