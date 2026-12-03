using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IZoneSettingsRepository
{
    Task<ZoneSettings?> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<ZoneSettings>> GetAllAsync();
}