using MDMS.Application.DTOs.Meters;

namespace MDMS.Application.Interfaces;

public interface IMeterService
{
    Task<MeterDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<MeterDto>> GetAllAsync();

    Task<IEnumerable<MeterDto>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<MeterDto>> GetByZoneIdAsync(Guid zoneId);
}