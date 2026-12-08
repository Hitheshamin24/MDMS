using MDMS.Application.Common;
using MDMS.Application.DTOs.Bills;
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

    public async Task<PagedResult<Bill>> GetPagedAsync(BillQueryRequest query)
    {
        IQueryable<Bill> q = _context.Bills
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .AsNoTracking();

        if (query.ZoneId.HasValue)
            q = q.Where(b => b.Meter != null && b.Meter.ZoneId == query.ZoneId.Value);

        if (query.CustomerId.HasValue)
            q = q.Where(b => b.CustomerId == query.CustomerId.Value);

        if (query.MeterId.HasValue)
            q = q.Where(b => b.MeterId == query.MeterId.Value);

        if (query.Status.HasValue)
            q = q.Where(b => b.Status == query.Status.Value);

        if (query.BillingMonthFrom.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(query.BillingMonthFrom.Value, DateTimeKind.Utc);
            q = q.Where(b => b.BillingMonth >= fromUtc);
        }

        if (query.BillingMonthTo.HasValue)
        {
            var toUtc = DateTime.SpecifyKind(query.BillingMonthTo.Value, DateTimeKind.Utc);
            q = q.Where(b => b.BillingMonth <= toUtc);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            q = q.Where(b =>
                EF.Functions.ILike(b.Customer.FullName, pattern) ||
                EF.Functions.ILike(b.Customer.Email, pattern) ||
                EF.Functions.ILike(b.Meter.MeterNumber, pattern));
        }

        var sortKey = query.SortBy?.Trim().ToLowerInvariant();
        var desc = string.IsNullOrWhiteSpace(sortKey) ? !string.Equals(query.SortDirection?.Trim(), "asc", StringComparison.OrdinalIgnoreCase) : query.IsDescending;

        q = (sortKey, desc) switch
        {
            ("amount", false) => q.OrderBy(b => b.Amount).ThenByDescending(b => b.BillingMonth),
            ("amount", true) => q.OrderByDescending(b => b.Amount).ThenByDescending(b => b.BillingMonth),
            ("duedate", false) => q.OrderBy(b => b.DueDate),
            ("duedate", true) => q.OrderByDescending(b => b.DueDate),
            ("status", false) => q.OrderBy(b => b.Status).ThenByDescending(b => b.BillingMonth),
            ("status", true) => q.OrderByDescending(b => b.Status).ThenByDescending(b => b.BillingMonth),
            ("customername", false) => q.OrderBy(b => b.Customer.FullName).ThenByDescending(b => b.BillingMonth),
            ("customername", true) => q.OrderByDescending(b => b.Customer.FullName).ThenByDescending(b => b.BillingMonth),
            ("meternumber", false) => q.OrderBy(b => b.Meter.MeterNumber).ThenByDescending(b => b.BillingMonth),
            ("meternumber", true) => q.OrderByDescending(b => b.Meter.MeterNumber).ThenByDescending(b => b.BillingMonth),
            (_, false) => q.OrderBy(b => b.BillingMonth).ThenBy(b => b.Customer.FullName),
            _ => q.OrderByDescending(b => b.BillingMonth).ThenBy(b => b.Customer.FullName)
        };

        var page = query.NormalizedPage;
        var pageSize = query.NormalizedPageSize;
        var (items, totalCount) = await q.ToPagedListAsync(page, pageSize);

        return PagedResult<Bill>.Create(items, totalCount, page, pageSize);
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

    public async Task<bool> ExistsForMeterAndMonthAsync(Guid meterId, DateTime billingMonthUtc)
    {
        return await _context.Bills
            .AnyAsync(b => b.MeterId == meterId && b.BillingMonth == billingMonthUtc);
    }

    public async Task<HashSet<Guid>> GetMeterIdsWithBillForMonthAsync(DateTime billingMonthUtc)
    {
        var ids = await _context.Bills
            .Where(b => b.BillingMonth == billingMonthUtc)
            .Select(b => b.MeterId)
            .ToListAsync();

        return ids.ToHashSet();
    }

    public async Task AddRangeAsync(IEnumerable<Bill> bills)
    {
        var billList = bills.ToList();
        if (billList.Count == 0)
            return;

        await _context.Bills.AddRangeAsync(billList);
        await _context.SaveChangesAsync();
    }
}