using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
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

    public async Task MarkCommandsQueuedAsync(
        IReadOnlyCollection<Guid> commandIds,
        CancellationToken cancellationToken = default)
    {
        if (commandIds.Count == 0)
            return;

        var commands = await _context.MeterCommands
            .Where(c => commandIds.Contains(c.Id) && c.Status == MeterCommandStatus.Pending)
            .ToListAsync(cancellationToken);

        if (commands.Count == 0)
            return;

        var now = DateTime.UtcNow;
        foreach (var command in commands)
        {
            command.Status = MeterCommandStatus.Queued;
            command.UpdatedAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<MeterCommand?> GetCommandForExecutionAsync(
        Guid commandId,
        CancellationToken cancellationToken = default)
    {
        return await _context.MeterCommands
            .Include(c => c.Meter)
            .Include(c => c.BulkCommandRequest)
                .ThenInclude(r => r.Commands)
            .FirstOrDefaultAsync(c => c.Id == commandId, cancellationToken);
    }

    public async Task<decimal?> GetLatestReadingValueAsync(
        Guid meterId,
        CancellationToken cancellationToken = default)
    {
        return await _context.MeterReadings
            .Where(r => r.MeterId == meterId)
            .OrderByDescending(r => r.ReadingTimeStamp)
            .Select(r => (decimal?)r.ReadingValue)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddMeterReadingAsync(
        MeterReading reading,
        CancellationToken cancellationToken = default)
    {
        await _context.MeterReadings.AddAsync(reading, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
