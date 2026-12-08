using MDMS.Application.Common;
using MDMS.Application.DTOs.Bills;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IBillService
{
    Task<BillDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<BillDto>> GetAllAsync();

    Task<PagedResult<BillDto>> GetPagedAsync(BillQueryRequest query);

    Task<IEnumerable<BillDto>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<BillDto>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<BillDto>> GetByMeterIdAsync(Guid meterId);

    Task<IEnumerable<BillDto>> GetByStatusAsync(BillStatus status);

    Task<IEnumerable<BillDto>> GetByZoneIdAndStatusAsync(Guid zoneId, BillStatus status);

    Task<IEnumerable<BillDto>> GetByCustomerIdAndStatusAsync(Guid customerId, BillStatus status);

    Task<ServiceResult<GenerateBillsResponseDto>> GenerateBillsAsync(
        GenerateBillRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}