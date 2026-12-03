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
}