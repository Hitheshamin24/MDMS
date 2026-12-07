using MDMS.Application.Common;
using MDMS.Application.DTOs.Settings;

namespace MDMS.Application.Interfaces;

public interface IEnterpriseSettingsService
{
    Task<EnterpriseSettingsDto?> GetAsync();

    Task<ServiceResult<EnterpriseSettingsDto>> UpdateAsync(
        UpdateEnterpriseSettingsRequest request,
        Guid? actorUserId);
}