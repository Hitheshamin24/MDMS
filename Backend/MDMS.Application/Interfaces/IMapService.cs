using MDMS.Application.Common;
using MDMS.Application.DTOs.Map;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IMapService
{
    Task<ServiceResult<EnterpriseMapDto>> GetMapOverviewAsync(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<EnterpriseMapDto>> GetZoneMapDetailsAsync(
        Guid zoneId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}
