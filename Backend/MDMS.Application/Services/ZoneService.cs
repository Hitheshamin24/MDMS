using MDMS.Application.DTOs.Zones;
using MDMS.Application.Interfaces;

namespace MDMS.Application.Services;

public class ZoneService : IZoneService
{
    private readonly IZoneRepository _zoneRepository;

    public ZoneService(IZoneRepository zoneRepository)
    {
        _zoneRepository = zoneRepository;
    }

    public async Task<ZoneDto?> GetByIdAsync(Guid id)
    {
        var zone = await _zoneRepository.GetByIdAsync(id);

        if (zone is null)
            return null;

        return MapToDto(zone);
    }

    public async Task<IEnumerable<ZoneDto>> GetAllAsync()
    {
        var zones = await _zoneRepository.GetAllAsync();

        return zones.Select(MapToDto);
    }

    public async Task<ZoneDto?> GetByAdminIdAsync(Guid adminId)
    {
        var zone = await _zoneRepository.GetByAdminIdAsync(adminId);

        if (zone is null)
            return null;

        return MapToDto(zone);
    }

    private static ZoneDto MapToDto(MDMS.Domain.Entities.Zone zone)
    {
        return new ZoneDto
        {
            Id = zone.Id,
            Name = zone.Name,
            Location = zone.Location,
            Pincode = zone.Pincode,
            Description = zone.Description,
            AssignedAdminId = zone.AssignedAdminId,
            AssignedAdminName = zone.AssignedAdmin?.FullName,
            IsActive = zone.IsActive
        };
    }
}