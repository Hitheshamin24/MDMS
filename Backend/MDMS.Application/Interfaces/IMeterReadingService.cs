using MDMS.Application.DTOs.Readings;

namespace MDMS.Application.Interfaces;

public interface IMeterReadingService
{
    Task<MeterReadingDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<MeterReadingDto>> GetAllAsync();

    Task<IEnumerable<MeterReadingDto>> GetByMeterIdAsync(Guid meterId);

    Task<IEnumerable<MeterReadingDto>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<MeterReadingDto>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<MeterReadingDto>> GetByMeterIdAndDateRangeAsync(
        Guid meterId,
        DateTime startDate,
        DateTime endDate);
}