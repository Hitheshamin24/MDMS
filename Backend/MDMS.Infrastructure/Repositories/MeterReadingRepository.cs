using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class MeterReadingRepository : IMeterReadingRepository
{
    private readonly ApplicationDbContext _context;

    public MeterReadingRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<MeterReading?> GetByIdAsync(Guid id)
    {
        return await _context.MeterReadings
            .Include(r => r.Meter)
            .FirstOrDefaultAsync(r => r.Id == id);
    }


    public async Task<IEnumerable<MeterReading>> GetAllAsync()
    {
        return await _context.MeterReadings
            .Include(r => r.Meter)
            .AsNoTracking()
            .OrderByDescending(r => r.ReadingTimeStamp)
            .Take(100)
            .ToListAsync();
    }


    public async Task<IEnumerable<MeterReading>> GetByMeterIdAsync(Guid meterId)
    {
        return await _context.MeterReadings
            .Include(r => r.Meter)
            .Where(r => r.MeterId == meterId)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<MeterReading>> GetByZoneIdAsync(Guid zoneId)
    {
        return await _context.MeterReadings
            .Include(r => r.Meter)
            .Where(r => r.Meter != null && r.Meter.ZoneId == zoneId)
            .AsNoTracking()
            .OrderByDescending(r => r.ReadingTimeStamp)
            .Take(100)
            .ToListAsync();
    }

    public async Task<IEnumerable<MeterReading>> GetByCustomerIdAsync(Guid customerId)
    {
        return await _context.MeterReadings
            .Include(r => r.Meter)
            .Where(r => r.Meter != null && r.Meter.CustomerId == customerId)
            .AsNoTracking()
            .OrderByDescending(r => r.ReadingTimeStamp)
            .Take(100)
            .ToListAsync();
    }

    public async Task<IEnumerable<MeterReading>> GetByMeterIdAndDateRangeAsync(
        Guid meterId,
        DateTime startDate,
        DateTime endDate)
    {
        return await _context.MeterReadings
            .Where(r =>
                r.MeterId == meterId &&
                r.ReadingTimeStamp >= startDate &&
                r.ReadingTimeStamp <= endDate)
            .OrderBy(r => r.ReadingTimeStamp)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<MeterReading?> GetLatestReadingBeforeAsync(Guid meterId, DateTime beforeUtc)
    {
        return await _context.MeterReadings
            .Where(r => r.MeterId == meterId && r.ReadingTimeStamp < beforeUtc)
            .OrderByDescending(r => r.ReadingTimeStamp)
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }
}