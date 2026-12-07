using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IZoneSettingsRepository
{
    Task<ZoneSettings?> GetByZoneIdAsync(Guid zoneId);

    Task<ZoneSettings?> GetTrackedByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<ZoneSettings>> GetAllAsync();

    Task AddAsync(ZoneSettings settings);

    Task UpdateAsync(ZoneSettings settings);
}