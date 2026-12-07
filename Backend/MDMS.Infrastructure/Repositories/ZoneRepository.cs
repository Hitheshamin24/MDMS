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