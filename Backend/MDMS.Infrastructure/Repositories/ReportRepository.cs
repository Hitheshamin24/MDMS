using MDMS.Application.DTOs.AuditLogs;
using MDMS.Application.DTOs.Reports;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly ApplicationDbContext _context;

    public ReportRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<DailyConsumptionAggregate>> GetZoneDailyConsumptionAsync(
        Guid zoneId,
        DateTime? startDate,
        DateTime? endDate)
    {
        var q = _context.BillDays
            .AsNoTracking()
            .Where(bd => bd.Bill.Meter.ZoneId == zoneId);

        q = ApplyDateFilter(q, startDate, endDate);
        return await AggregateByDayAsync(q);
    }

    public Task<int> GetActiveMeterCountByZoneAsync(Guid zoneId) =>
        _context.Meters.CountAsync(m => m.ZoneId == zoneId && m.Status == MeterStatus.Active);

    public async Task<List<DailyConsumptionAggregate>> GetMeterDailyConsumptionAsync(
        Guid meterId,
        DateTime? startDate,
        DateTime? endDate)
    {
        var q = _context.BillDays
            .AsNoTracking()
            .Where(bd => bd.Bill.MeterId == meterId);

        q = ApplyDateFilter(q, startDate, endDate);
        return await AggregateByDayAsync(q);
    }

    public async Task<(decimal? LatestValue, DateTime? LatestTimestamp, decimal TotalBilledAmount)> GetMeterSummaryAsync(
        Guid meterId)
    {
        var latestReading = await _context.MeterReadings
            .AsNoTracking()
            .Where(r => r.MeterId == meterId)
            .OrderByDescending(r => r.ReadingTimeStamp)
            .Select(r => new { r.ReadingValue, r.ReadingTimeStamp })
            .FirstOrDefaultAsync();

        var totalBilled = await _context.Bills
            .AsNoTracking()
            .Where(b => b.MeterId == meterId)
            .SumAsync(b => (decimal?)b.Amount) ?? 0m;

        return (latestReading?.ReadingValue, latestReading?.ReadingTimeStamp, totalBilled);
    }

    public async Task<EnterpriseComparisonReportDto> GetEnterpriseComparisonAsync(
        DateTime? startDate,
        DateTime? endDate)
    {
        var zones = await _context.Zones
            .AsNoTracking()
            .OrderBy(z => z.Name)
            .Select(z => new { z.Id, z.Name, z.Location })
            .ToListAsync();

        var meterCounts = await _context.Meters
            .AsNoTracking()
            .GroupBy(m => m.ZoneId)
            .Select(g => new
            {
                ZoneId = g.Key,
                Active = g.Count(m => m.Status == MeterStatus.Active),
                Inactive = g.Count(m => m.Status != MeterStatus.Active)
            })
            .ToDictionaryAsync(x => x.ZoneId);

        var billDayQuery = ApplyDateFilter(_context.BillDays.AsNoTracking(), startDate, endDate);
        var consumptionByZone = await billDayQuery
            .GroupBy(bd => bd.Bill.Meter.ZoneId)
            .Select(g => new
            {
                ZoneId = g.Key,
                TotalConsumption = g.Sum(x => x.Consumption)
            })
            .ToDictionaryAsync(x => x.ZoneId, x => x.TotalConsumption);

        var billQuery = _context.Bills.AsNoTracking();
        if (startDate.HasValue)
        {
            var utcStart = NormalizeUtc(startDate.Value);
            billQuery = billQuery.Where(b => b.BillingMonth >= utcStart);
        }

        if (endDate.HasValue)
        {
            var utcEnd = NormalizeUtc(endDate.Value);
            billQuery = billQuery.Where(b => b.BillingMonth <= utcEnd);
        }

        var billingByZone = await billQuery
            .GroupBy(b => b.Meter.ZoneId)
            .Select(g => new
            {
                ZoneId = g.Key,
                Total = g.Sum(b => b.Amount),
                Paid = g.Where(b => b.Status == BillStatus.Paid).Sum(b => b.Amount),
                Outstanding = g.Where(b => b.Status != BillStatus.Paid).Sum(b => b.Amount)
            })
            .ToDictionaryAsync(x => x.ZoneId);

        var alertsByZone = await _context.Alerts
            .AsNoTracking()
            .GroupBy(a => a.ZoneId)
            .Select(g => new { ZoneId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ZoneId, x => x.Count);

        var items = new List<EnterpriseZoneComparisonItemDto>(zones.Count);
        foreach (var z in zones)
        {
            meterCounts.TryGetValue(z.Id, out var mc);
            consumptionByZone.TryGetValue(z.Id, out var consumption);
            billingByZone.TryGetValue(z.Id, out var billing);
            alertsByZone.TryGetValue(z.Id, out var alertCount);

            items.Add(new EnterpriseZoneComparisonItemDto
            {
                ZoneId = z.Id,
                ZoneName = z.Name,
                Location = z.Location,
                ActiveMeters = mc?.Active ?? 0,
                InactiveMeters = mc?.Inactive ?? 0,
                TotalConsumption = Math.Round(consumption, 2),
                TotalBilledAmount = Math.Round(billing?.Total ?? 0m, 2),
                PaidAmount = Math.Round(billing?.Paid ?? 0m, 2),
                PendingOrOverdueAmount = Math.Round(billing?.Outstanding ?? 0m, 2),
                AlertCount = alertCount
            });
        }

        return new EnterpriseComparisonReportDto
        {
            TotalConsumption = Math.Round(items.Sum(i => i.TotalConsumption), 2),
            TotalBilledAmount = Math.Round(items.Sum(i => i.TotalBilledAmount), 2),
            TotalPaidAmount = Math.Round(items.Sum(i => i.PaidAmount), 2),
            TotalOutstandingAmount = Math.Round(items.Sum(i => i.PendingOrOverdueAmount), 2),
            Zones = items
        };
    }

    public async Task<AuditReportSummaryDto> GetAuditSummaryAsync(
        Guid? zoneId,
        DateTime? startDate,
        DateTime? endDate)
    {
        var q = _context.AuditLogs
            .Include(a => a.User)
            .AsNoTracking();

        if (zoneId.HasValue)
            q = q.Where(a => a.User != null && a.User.ZoneId == zoneId.Value);

        if (startDate.HasValue)
        {
            var utcStart = NormalizeUtc(startDate.Value);
            q = q.Where(a => a.CreatedAt >= utcStart);
        }

        if (endDate.HasValue)
        {
            var utcEnd = NormalizeUtc(endDate.Value);
            q = q.Where(a => a.CreatedAt <= utcEnd);
        }

        var total = await q.CountAsync();
        var success = await q.CountAsync(a => a.Status.ToLower() == "success");
        var failed = await q.CountAsync(a => a.Status.ToLower() == "failed");

        var byAction = await q
            .GroupBy(a => a.Action)
            .Select(g => new AuditGroupCountDto { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        var byResource = await q
            .GroupBy(a => a.Resource)
            .Select(g => new AuditGroupCountDto { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        var recent = await q
            .OrderByDescending(a => a.CreatedAt)
            .Take(50)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                UserId = a.UserId,
                UserName = a.User != null ? a.User.FullName : null,
                Action = a.Action,
                Resource = a.Resource,
                Status = a.Status,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        return new AuditReportSummaryDto
        {
            TotalEvents = total,
            SuccessCount = success,
            FailedCount = failed,
            ByAction = byAction,
            ByResource = byResource,
            RecentLogs = recent
        };
    }

    public async Task<Bill?> GetBillWithDetailsAsync(Guid billId)
    {
        return await _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
                .ThenInclude(m => m.Zone)
            .Include(b => b.BillDays)
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == billId);
    }

    private static IQueryable<BillDay> ApplyDateFilter(
        IQueryable<BillDay> q,
        DateTime? startDate,
        DateTime? endDate)
    {
        if (startDate.HasValue)
        {
            var utcStart = NormalizeUtc(startDate.Value);
            q = q.Where(bd => bd.ReadingDate >= utcStart);
        }

        if (endDate.HasValue)
        {
            var utcEnd = NormalizeUtc(endDate.Value);
            q = q.Where(bd => bd.ReadingDate <= utcEnd);
        }

        return q;
    }

    private static async Task<List<DailyConsumptionAggregate>> AggregateByDayAsync(IQueryable<BillDay> q)
    {
        var grouped = await q
            .GroupBy(bd => new { bd.ReadingDate.Year, bd.ReadingDate.Month, bd.ReadingDate.Day })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                g.Key.Day,
                TotalConsumption = g.Sum(x => x.Consumption),
                TotalCost = g.Sum(x => x.Cost),
                Count = g.Count()
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ThenBy(x => x.Day)
            .ToListAsync();

        return grouped
            .Select(x => new DailyConsumptionAggregate(
                new DateTime(x.Year, x.Month, x.Day, 0, 0, 0, DateTimeKind.Utc),
                x.TotalConsumption,
                x.TotalCost,
                x.Count))
            .ToList();
    }

    private static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
