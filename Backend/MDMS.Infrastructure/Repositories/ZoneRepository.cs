using MDMS.Application.Common;
using MDMS.Application.DTOs.Zones;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class ZoneRepository : IZoneRepository
{
    private readonly ApplicationDbContext _context;

    public ZoneRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Zone?> GetByIdAsync(Guid id)
    {
        return await _context.Zones
            .Include(z => z.AssignedAdmin)
            .FirstOrDefaultAsync(z => z.Id == id);
    }

    public async Task<IEnumerable<Zone>> GetAllAsync()
    {
        return await _context.Zones
            .Include(z => z.AssignedAdmin)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<PagedResult<Zone>> GetPagedAsync(ZoneQueryRequest query, Guid? scopedZoneId = null)
    {
        IQueryable<Zone> q = _context.Zones
            .Include(z => z.AssignedAdmin)
            .AsNoTracking();

        if (scopedZoneId.HasValue)
            q = q.Where(z => z.Id == scopedZoneId.Value);

        if (query.IsActive.HasValue)
            q = q.Where(z => z.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            q = q.Where(z =>
                EF.Functions.ILike(z.Name, pattern) ||
                EF.Functions.ILike(z.Location, pattern) ||
                EF.Functions.ILike(z.Pincode, pattern) ||
                EF.Functions.ILike(z.Description, pattern) ||
                (z.AssignedAdmin != null && EF.Functions.ILike(z.AssignedAdmin.FullName, pattern)));
        }

        q = (query.SortBy?.Trim().ToLowerInvariant(), query.IsDescending) switch
        {
            ("location", false) => q.OrderBy(z => z.Location).ThenBy(z => z.Name),
            ("location", true) => q.OrderByDescending(z => z.Location).ThenBy(z => z.Name),
            ("pincode", false) => q.OrderBy(z => z.Pincode).ThenBy(z => z.Name),
            ("pincode", true) => q.OrderByDescending(z => z.Pincode).ThenBy(z => z.Name),
            ("isactive", false) => q.OrderBy(z => z.IsActive).ThenBy(z => z.Name),
            ("isactive", true) => q.OrderByDescending(z => z.IsActive).ThenBy(z => z.Name),
            (_, true) => q.OrderByDescending(z => z.Name),
            _ => q.OrderBy(z => z.Name)
        };

        var page = query.NormalizedPage;
        var pageSize = query.NormalizedPageSize;
        var (items, totalCount) = await q.ToPagedListAsync(page, pageSize);

        return PagedResult<Zone>.Create(items, totalCount, page, pageSize);
    }

    public async Task<Zone?> GetByAdminIdAsync(Guid adminId)
    {
        return await _context.Zones
            .Include(z => z.AssignedAdmin)
            .AsNoTracking()
            .FirstOrDefaultAsync(z => z.AssignedAdminId == adminId);
    }

    public async Task<bool> ExistsByNameAsync(string name, Guid? excludeZoneId = null)
    {
        var normalized = name.Trim().ToLower();

        return await _context.Zones.AnyAsync(z =>
            z.Name.ToLower() == normalized &&
            (!excludeZoneId.HasValue || z.Id != excludeZoneId.Value));
    }

    public async Task<bool> HasActiveMetersAsync(Guid zoneId)
    {
        return await _context.Meters.AnyAsync(m =>
            m.ZoneId == zoneId && m.Status == MeterStatus.Active);
    }

    public async Task AddAsync(Zone zone)
    {
        _context.Zones.Add(zone);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Zone zone)
    {
        zone.UpdatedAt = DateTime.UtcNow;
        if (_context.Entry(zone).State == EntityState.Detached)
            _context.Zones.Update(zone);

        await _context.SaveChangesAsync();
    }
}