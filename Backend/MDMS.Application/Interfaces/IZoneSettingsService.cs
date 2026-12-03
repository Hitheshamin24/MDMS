using MDMS.Application.DTOs.Settings;

namespace MDMS.Application.Interfaces;

public interface IZoneSettingsService
{
    Task<ZoneSettingsDto?> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<ZoneSettingsDto>> GetAllAsync();
}