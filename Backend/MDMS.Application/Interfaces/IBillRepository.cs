using MDMS.Application.Common;
using MDMS.Application.DTOs.Bills;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IBillRepository
{
    Task<Bill?> GetByIdAsync(Guid id);

    Task<IEnumerable<Bill>> GetAllAsync();

    Task<PagedResult<Bill>> GetPagedAsync(BillQueryRequest query);

    Task<IEnumerable<Bill>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<Bill>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<Bill>> GetByMeterIdAsync(Guid meterId);

    Task<IEnumerable<Bill>> GetByStatusAsync(BillStatus status);

    Task<IEnumerable<Bill>> GetByZoneIdAndStatusAsync(Guid zoneId, BillStatus status);

    Task<IEnumerable<Bill>> GetByCustomerIdAndStatusAsync(Guid customerId, BillStatus status);

    Task<bool> ExistsForMeterAndMonthAsync(Guid meterId, DateTime billingMonthUtc);

    Task<HashSet<Guid>> GetMeterIdsWithBillForMonthAsync(DateTime billingMonthUtc);

    Task AddRangeAsync(IEnumerable<Bill> bills);
}