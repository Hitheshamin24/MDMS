using MDMS.Application.DTOs.Zones;

namespace MDMS.Application.Interfaces;

public interface IZoneService
{
    Task<ZoneDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<ZoneDto>> GetAllAsync();

    Task<ZoneDto?> GetByAdminIdAsync(Guid adminId);
}