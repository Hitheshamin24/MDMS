using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class BulkMeterCommandRepository : IBulkMeterCommandRepository
{
    private readonly ApplicationDbContext _context;

    public BulkMeterCommandRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddRequestAsync(BulkCommandRequest request)
    {
        _context.BulkCommandRequests.Add(request);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Meter>> GetMetersByIdsAsync(IReadOnlyCollection<Guid> meterIds)
    {
        return await _context.Meters
            .Where(m => meterIds.Contains(m.Id))
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<BulkCommandRequest?> GetRequestByIdAsync(Guid requestId)
    {
        return await _context.BulkCommandRequests
            .Include(r => r.Requester)
            .Include(r => r.Commands)
                .ThenInclude(c => c.Meter)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requestId);
    }

    public async Task<List<BulkCommandRequest>> GetRequestsAsync(Guid? zoneId = null)
    {
        IQueryable<BulkCommandRequest> query = _context.BulkCommandRequests
            .Include(r => r.Requester)
            .Include(r => r.Commands)
                .ThenInclude(c => c.Meter)
            .AsNoTracking();

        if (zoneId.HasValue)
        {
            query = query.Where(r => r.Commands.Any(c => c.Meter.ZoneId == zoneId.Value));
        }

        return await query
            .OrderByDescending(r => r.CreatedAt)
            .Take(100)
            .ToListAsync();
    }

    public async Task<List<MeterCommand>> GetCommandsByRequestIdAsync(Guid requestId)
    {
        return await _context.MeterCommands
            .Include(c => c.Meter)
            .Where(c => c.BulkCommandRequestId == requestId)
            .OrderBy(c => c.Meter.MeterNumber)
            .AsNoTracking()
            .ToListAsync();
    }
}
