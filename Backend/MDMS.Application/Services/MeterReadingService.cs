using MDMS.Application.DTOs.Readings;
using MDMS.Application.Interfaces;

namespace MDMS.Application.Services;

public class MeterReadingService : IMeterReadingService
{
    private readonly IMeterReadingRepository _readingRepository;

    public MeterReadingService(IMeterReadingRepository readingRepository)
    {
        _readingRepository = readingRepository;
    }

    public async Task<MeterReadingDto?> GetByIdAsync(Guid id)
    {
        var reading = await _readingRepository.GetByIdAsync(id);

        return reading is null ? null : MapToDto(reading);
    }

    public async Task<IEnumerable<MeterReadingDto>> GetAllAsync()
    {
        var readings = await _readingRepository.GetAllAsync();

        return readings.Select(MapToDto);
    }

    public async Task<IEnumerable<MeterReadingDto>> GetByMeterIdAsync(Guid meterId)
    {
        var readings = await _readingRepository.GetByMeterIdAsync(meterId);

        return readings.Select(MapToDto);
    }

    public async Task<IEnumerable<MeterReadingDto>> GetByZoneIdAsync(Guid zoneId)
    {
        var readings = await _readingRepository.GetByZoneIdAsync(zoneId);

        return readings.Select(MapToDto);
    }

    public async Task<IEnumerable<MeterReadingDto>> GetByCustomerIdAsync(Guid customerId)
    {
        var readings = await _readingRepository.GetByCustomerIdAsync(customerId);

        return readings.Select(MapToDto);
    }

    public async Task<IEnumerable<MeterReadingDto>> GetByMeterIdAndDateRangeAsync(
        Guid meterId,
        DateTime startDate,
        DateTime endDate)
    {
        var readings = await _readingRepository
            .GetByMeterIdAndDateRangeAsync(meterId, startDate, endDate);

        return readings.Select(MapToDto);
    }

    private static MeterReadingDto MapToDto(
        MDMS.Domain.Entities.MeterReading reading)
    {
        return new MeterReadingDto
        {
            Id = reading.Id,
            MeterId = reading.MeterId,
            MeterNumber = reading.Meter?.MeterNumber,
            ReadingValue = reading.ReadingValue,
            ReadingTimestamp = reading.ReadingTimeStamp,
            Source = reading.Source,
            Notes = reading.Notes
        };
    }
}