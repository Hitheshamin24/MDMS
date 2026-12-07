using MDMS.Application.Common;
using MDMS.Application.DTOs.Settings;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;

namespace MDMS.Application.Services;

public class EnterpriseSettingsService : IEnterpriseSettingsService
{
    private readonly IEnterpriseSettingsRepository _settingsRepository;
    private readonly IAuditLogService _auditLogService;

    public EnterpriseSettingsService(
        IEnterpriseSettingsRepository settingsRepository,
        IAuditLogService auditLogService)
    {
        _settingsRepository = settingsRepository;
        _auditLogService = auditLogService;
    }

    public async Task<EnterpriseSettingsDto?> GetAsync()
    {
        var settings = await _settingsRepository.GetAsync();

        return settings is null ? null : MapToDto(settings);
    }

    public async Task<ServiceResult<EnterpriseSettingsDto>> UpdateAsync(
        UpdateEnterpriseSettingsRequest request,
        Guid? actorUserId)
    {
        var timeZone = request.TimeZone.Trim();
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
        {
            return ServiceResult<EnterpriseSettingsDto>.Failure(
                $"Invalid time zone identifier '{timeZone}'.",
                ServiceErrorType.Validation);
        }

        var settings = await _settingsRepository.GetTrackedAsync();
        if (settings is null)
        {
            settings = new EnterpriseSettings
            {
                DataRetentionPeriodDays = request.DataRetentionPeriodDays,
                AutoLogoutMinutes = request.AutoLogoutMinutes,
                AuditRetentionPeriodDays = request.AuditRetentionPeriodDays,
                TimeZone = timeZone,
                DefaultLanguage = request.DefaultLanguage.Trim(),
                Currency = request.Currency.Trim().ToUpperInvariant(),
                DefaultEmailNotificationsEnabled = request.DefaultEmailNotificationsEnabled,
                DefaultSmsNotificationsEnabled = request.DefaultSmsNotificationsEnabled
            };

            await _settingsRepository.AddAsync(settings);
        }
        else
        {
            settings.DataRetentionPeriodDays = request.DataRetentionPeriodDays;
            settings.AutoLogoutMinutes = request.AutoLogoutMinutes;
            settings.AuditRetentionPeriodDays = request.AuditRetentionPeriodDays;
            settings.TimeZone = timeZone;
            settings.DefaultLanguage = request.DefaultLanguage.Trim();
            settings.Currency = request.Currency.Trim().ToUpperInvariant();
            settings.DefaultEmailNotificationsEnabled = request.DefaultEmailNotificationsEnabled;
            settings.DefaultSmsNotificationsEnabled = request.DefaultSmsNotificationsEnabled;

            await _settingsRepository.UpdateAsync(settings);
        }

        await _auditLogService.LogAsync(actorUserId, "Update", "EnterpriseSettings", "Success");

        return ServiceResult<EnterpriseSettingsDto>.Success(MapToDto(settings));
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