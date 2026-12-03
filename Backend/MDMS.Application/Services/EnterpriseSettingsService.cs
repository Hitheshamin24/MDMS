using MDMS.Application.DTOs.Settings;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;

namespace MDMS.Application.Services;

public class EnterpriseSettingsService : IEnterpriseSettingsService
{
    private readonly IEnterpriseSettingsRepository _settingsRepository;

    public EnterpriseSettingsService(
        IEnterpriseSettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
    }

    public async Task<EnterpriseSettingsDto?> GetAsync()
    {
        var settings = await _settingsRepository.GetAsync();

        return settings is null ? null : MapToDto(settings);
    }

    private static EnterpriseSettingsDto MapToDto(
        EnterpriseSettings settings)
    {
        return new EnterpriseSettingsDto
        {
            Id = settings.Id,
            DataRetentionPeriodDays = settings.DataRetentionPeriodDays,
            AutoLogoutMinutes = settings.AutoLogoutMinutes,
            AuditRetentionPeriodDays = settings.AuditRetentionPeriodDays,
            TimeZone = settings.TimeZone,
            DefaultLanguage = settings.DefaultLanguage,
            Currency = settings.Currency,
            DefaultEmailNotificationsEnabled =
                settings.DefaultEmailNotificationsEnabled,
            DefaultSmsNotificationsEnabled =
                settings.DefaultSmsNotificationsEnabled
        };
    }
}