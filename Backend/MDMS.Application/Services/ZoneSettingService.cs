using MDMS.Application.Common;
using MDMS.Application.DTOs.Settings;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class ZoneSettingsService : IZoneSettingsService
{
    private readonly IZoneSettingsRepository _zoneSettingsRepository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IAuditLogService _auditLogService;

    public ZoneSettingsService(
        IZoneSettingsRepository zoneSettingsRepository,
        IZoneRepository zoneRepository,
        IAuditLogService auditLogService)
    {
        _zoneSettingsRepository = zoneSettingsRepository;
        _zoneRepository = zoneRepository;
        _auditLogService = auditLogService;
    }

    public async Task<ZoneSettingsDto?> GetByZoneIdAsync(Guid zoneId)
    {
        var settings = await _zoneSettingsRepository.GetByZoneIdAsync(zoneId);

        return settings is null ? null : MapToDto(settings);
    }

    public async Task<IEnumerable<ZoneSettingsDto>> GetAllAsync()
    {
        var settings = await _zoneSettingsRepository.GetAllAsync();

        return settings.Select(MapToDto);
    }

    public async Task<ServiceResult<ZoneSettingsDto>> UpdateByZoneIdAsync(
        Guid zoneId,
        UpdateZoneSettingsRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<ZoneSettingsDto>.Failure(
                "Customers are not permitted to update zone settings.",
                ServiceErrorType.Forbidden);
        }

        if (actorRole == UserRole.ZoneAdmin &&
            (actorZoneId is not Guid adminZoneId || adminZoneId != zoneId))
        {
            return ServiceResult<ZoneSettingsDto>.Failure(
                "ZoneAdmins can only update settings for their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        if (request.LowConsumptionThreshold >= request.HighConsumptionThreshold)
        {
            return ServiceResult<ZoneSettingsDto>.Failure(
                "Low consumption threshold must be less than high consumption threshold.",
                ServiceErrorType.Validation);
        }

        var zone = await _zoneRepository.GetByIdAsync(zoneId);
        if (zone is null)
        {
            return ServiceResult<ZoneSettingsDto>.Failure(
                "Zone not found.",
                ServiceErrorType.NotFound);
        }

        var settings = await _zoneSettingsRepository.GetTrackedByZoneIdAsync(zoneId);
        if (settings is null)
        {
            settings = new ZoneSettings
            {
                ZoneId = zoneId,
                HighConsumptionThreshold = request.HighConsumptionThreshold,
                LowConsumptionThreshold = request.LowConsumptionThreshold,
                AbnormalReadingFrequencyMinutes = request.AbnormalReadingFrequencyMinutes,
                InactiveMeterDurationDays = request.InactiveMeterDurationDays,
                EmailNotificationsEnabled = request.EmailNotificationsEnabled,
                SmsNotificationsEnabled = request.SmsNotificationsEnabled
            };

            await _zoneSettingsRepository.AddAsync(settings);
        }
        else
        {
            settings.HighConsumptionThreshold = request.HighConsumptionThreshold;
            settings.LowConsumptionThreshold = request.LowConsumptionThreshold;
            settings.AbnormalReadingFrequencyMinutes = request.AbnormalReadingFrequencyMinutes;
            settings.InactiveMeterDurationDays = request.InactiveMeterDurationDays;
            settings.EmailNotificationsEnabled = request.EmailNotificationsEnabled;
            settings.SmsNotificationsEnabled = request.SmsNotificationsEnabled;

            await _zoneSettingsRepository.UpdateAsync(settings);
        }

        settings.Zone = zone;
        await _auditLogService.LogAsync(actorUserId, "Update", "ZoneSettings", "Success");

        return ServiceResult<ZoneSettingsDto>.Success(MapToDto(settings));
    }

    private static ZoneSettingsDto MapToDto(ZoneSettings settings)
    {
        return new ZoneSettingsDto
        {
            Id = settings.Id,
            ZoneId = settings.ZoneId,
            ZoneName = settings.Zone?.Name,
            HighConsumptionThreshold = settings.HighConsumptionThreshold,
            LowConsumptionThreshold = settings.LowConsumptionThreshold,
            AbnormalReadingFrequencyMinutes =
                settings.AbnormalReadingFrequencyMinutes,
            InactiveMeterDurationDays = settings.InactiveMeterDurationDays,
            EmailNotificationsEnabled = settings.EmailNotificationsEnabled,
            SmsNotificationsEnabled = settings.SmsNotificationsEnabled
        };
    }
}