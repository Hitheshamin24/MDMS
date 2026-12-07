using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class ZoneSettingsRepository : IZoneSettingsRepository
{
    private readonly ApplicationDbContext _context;

    public ZoneSettingsRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ZoneSettings?> GetByZoneIdAsync(Guid zoneId)
    {
        return await _context.ZoneSettings
            .Include(s => s.Zone)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ZoneId == zoneId);
    }

    public async Task<ZoneSettings?> GetTrackedByZoneIdAsync(Guid zoneId)
    {
        return await _context.ZoneSettings
            .FirstOrDefaultAsync(s => s.ZoneId == zoneId);
    }

    public async Task<IEnumerable<ZoneSettings>> GetAllAsync()
    {
        return await _context.ZoneSettings
            .Include(s => s.Zone)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task AddAsync(ZoneSettings settings)
    {
        _context.ZoneSettings.Add(settings);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ZoneSettings settings)
    {
        settings.UpdatedAt = DateTime.UtcNow;
        if (_context.Entry(settings).State == EntityState.Detached)
            _context.ZoneSettings.Update(settings);

        await _context.SaveChangesAsync();
    }
}