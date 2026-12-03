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
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Alert>> GetByZoneIdAsync(Guid zoneId)
    {
        return await _context.Alerts
            .Include(a => a.Zone)
            .Include(a => a.Meter)
            .Include(a => a.Customer)
            .Where(a => a.ZoneId == zoneId)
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
}