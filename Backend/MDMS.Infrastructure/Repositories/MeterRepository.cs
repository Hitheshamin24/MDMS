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