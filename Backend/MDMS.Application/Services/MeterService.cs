using MDMS.Application.DTOs.Meters;
using MDMS.Application.Interfaces;

namespace MDMS.Application.Services;

public class MeterService : IMeterService
{
    private readonly IMeterRepository _meterRepository;

    public MeterService(IMeterRepository meterRepository)
    {
        _meterRepository = meterRepository;
    }

    public async Task<MeterDto?> GetByIdAsync(Guid id)
    {
        var meter = await _meterRepository.GetByIdAsync(id);

        return meter is null ? null : MapToDto(meter);
    }

    public async Task<IEnumerable<MeterDto>> GetAllAsync()
    {
        var meters = await _meterRepository.GetAllAsync();

        return meters.Select(MapToDto);
    }

    public async Task<IEnumerable<MeterDto>> GetByCustomerIdAsync(Guid customerId)
    {
        var meters = await _meterRepository.GetByCustomerIdAsync(customerId);

        return meters.Select(MapToDto);
    }

    public async Task<IEnumerable<MeterDto>> GetByZoneIdAsync(Guid zoneId)
    {
        var meters = await _meterRepository.GetByZoneIdAsync(zoneId);

        return meters.Select(MapToDto);
    }

    private static MeterDto MapToDto(MDMS.Domain.Entities.Meter meter)
    {
        return new MeterDto
        {
            Id = meter.Id,
            MeterNumber = meter.MeterNumber,
            CustomerId = meter.CustomerId,
            CustomerName = meter.Customer?.FullName,
            ZoneId = meter.ZoneId,
            ZoneName = meter.Zone?.Name,
            Status = meter.Status,
            InstalledDate = meter.InstalledDate,
            TariffCategory = meter.TariffCategory
        };
    }
}