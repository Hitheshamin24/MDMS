using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IMeterReadingRepository
{
    Task<MeterReading?> GetByIdAsync(Guid id);

    Task<IEnumerable<MeterReading>> GetAllAsync();

    Task<IEnumerable<MeterReading>> GetByMeterIdAsync(Guid meterId);

    Task<IEnumerable<MeterReading>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<MeterReading>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<MeterReading>> GetByMeterIdAndDateRangeAsync(
        Guid meterId,
        DateTime startDate,
        DateTime endDate);

    Task<MeterReading?> GetLatestReadingBeforeAsync(Guid meterId, DateTime beforeUtc);
}