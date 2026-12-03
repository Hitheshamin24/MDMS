using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IEnterpriseSettingsRepository
{
    Task<EnterpriseSettings?> GetAsync();
}