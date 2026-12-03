using MDMS.Application.DTOs.Settings;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;

namespace MDMS.Application.Services;

public class ZoneSettingsService : IZoneSettingsService
{
    private readonly IZoneSettingsRepository _zoneSettingsRepository;

    public ZoneSettingsService(
        IZoneSettingsRepository zoneSettingsRepository)
    {
        _zoneSettingsRepository = zoneSettingsRepository;
    }

    public async Task<ZoneSettingsDto?> GetByZoneIdAsync(Guid zoneId)
    {
        var settings = await _zoneSettingsRepository.GetByZoneIdAsync(zoneId);

        return settings is null ? null : MapToDto(settings);
    }

    public async Task<IEnumerable<ZoneSettingsDto>> GetAllAsync()
    {
        var settings = await _zoneSettingsRepository.GetAllAsync();

        return settings.Select(MapToDto);
    }

    private static ZoneSettingsDto MapToDto(ZoneSettings settings)
    {
        return new ZoneSettingsDto
        {
            Id = settings.Id,
            ZoneId = settings.ZoneId,
            ZoneName = settings.Zone?.Name,
            HighConsumptionThreshold = settings.HighConsumptionThreshold,
            LowConsumptionThreshold = settings.LowConsumptionThreshold,
            AbnormalReadingFrequencyMinutes =
                settings.AbnormalReadingFrequencyMinutes,
            InactiveMeterDurationDays = settings.InactiveMeterDurationDays,
            EmailNotificationsEnabled = settings.EmailNotificationsEnabled,
            SmsNotificationsEnabled = settings.SmsNotificationsEnabled
        };
    }
}