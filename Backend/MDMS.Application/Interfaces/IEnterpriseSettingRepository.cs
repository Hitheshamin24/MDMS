using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IEnterpriseSettingsRepository
{
    Task<EnterpriseSettings?> GetAsync();

    Task<EnterpriseSettings?> GetTrackedAsync();

    Task AddAsync(EnterpriseSettings settings);

    Task UpdateAsync(EnterpriseSettings settings);
}