using MDMS.Application.DTOs.Settings;

namespace MDMS.Application.Interfaces;

public interface IEnterpriseSettingsService
{
    Task<EnterpriseSettingsDto?> GetAsync();
}