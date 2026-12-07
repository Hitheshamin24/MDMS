using MDMS.Application.Common;
using MDMS.Application.DTOs.Meters;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IMeterService
{
    Task<MeterDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<MeterDto>> GetAllAsync();

    Task<PagedResult<MeterDto>> GetPagedAsync(MeterQueryRequest query);

    Task<IEnumerable<MeterDto>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<MeterDto>> GetByZoneIdAsync(Guid zoneId);

    Task<ServiceResult<MeterDto>> CreateAsync(
        CreateMeterRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<MeterDto>> UpdateAsync(
        Guid id,
        UpdateMeterRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<MeterDto>> SetStatusAsync(
        Guid id,
        MeterStatus status,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}