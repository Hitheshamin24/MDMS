using MDMS.Application.Common;
using MDMS.Application.DTOs.Settings;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IZoneSettingsService
{
    Task<ZoneSettingsDto?> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<ZoneSettingsDto>> GetAllAsync();

    Task<ServiceResult<ZoneSettingsDto>> UpdateByZoneIdAsync(
        Guid zoneId,
        UpdateZoneSettingsRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}