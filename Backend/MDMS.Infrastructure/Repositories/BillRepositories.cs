using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class BillRepository : IBillRepository
{
    private readonly ApplicationDbContext _context;

    public BillRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Bill?> GetByIdAsync(Guid id)
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .Include(b => b.BillDays)
            .FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<IEnumerable<Bill>> GetAllAsync()
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Bill>> GetByCustomerIdAsync(Guid customerId)
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .Where(b => b.CustomerId == customerId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Bill>> GetByZoneIdAsync(Guid zoneId)
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .Where(b => b.Meter != null && b.Meter.ZoneId == zoneId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Bill>> GetByMeterIdAsync(Guid meterId)
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .Where(b => b.MeterId == meterId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Bill>> GetByStatusAsync(BillStatus status)
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .Where(b => b.Status == status)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Bill>> GetByZoneIdAndStatusAsync(Guid zoneId, BillStatus status)
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .Where(b => b.Meter != null && b.Meter.ZoneId == zoneId && b.Status == status)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Bill>> GetByCustomerIdAndStatusAsync(Guid customerId, BillStatus status)
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .Where(b => b.CustomerId == customerId && b.Status == status)
            .AsNoTracking()
            .ToListAsync();
    }
}