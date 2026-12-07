using MDMS.Application.Common;
using MDMS.Application.DTOs.Zones;

namespace MDMS.Application.Interfaces;

public interface IZoneService
{
    Task<ZoneDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<ZoneDto>> GetAllAsync();

    Task<ZoneDto?> GetByAdminIdAsync(Guid adminId);

    Task<ServiceResult<ZoneDto>> CreateAsync(CreateZoneRequest request, Guid? actorUserId);

    Task<ServiceResult<ZoneDto>> UpdateAsync(Guid id, UpdateZoneRequest request, Guid? actorUserId);

    Task<ServiceResult<ZoneDto>> SetActiveStatusAsync(Guid id, bool isActive, Guid? actorUserId);
}