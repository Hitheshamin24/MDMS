using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MDMS.Application.Services;

public class AlertService : IAlertService
{
    private readonly IAlertRepository _alertRepository;
    private readonly IZoneSettingsRepository _zoneSettingsRepository;
    private readonly IMeterRepository _meterRepository;
    private readonly AlertSettings _alertSettings;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<AlertService> _logger;

    public AlertService(
        IAlertRepository alertRepository,
        IZoneSettingsRepository zoneSettingsRepository,
        IMeterRepository meterRepository,
        IOptions<AlertSettings> alertSettings,
        IAuditLogService auditLogService,
        ILogger<AlertService> logger)
    {
        _alertRepository = alertRepository;
        _zoneSettingsRepository = zoneSettingsRepository;
        _meterRepository = meterRepository;
        _alertSettings = alertSettings.Value;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    public async Task<AlertDto?> GetByIdAsync(Guid id)
    {
        var alert = await _alertRepository.GetByIdAsync(id);

        return alert is null ? null : MapToDto(alert);
    }

    public async Task<IEnumerable<AlertDto>> GetAllAsync()
    {
        var alerts = await _alertRepository.GetAllAsync();

        return alerts.Select(MapToDto);
    }

    public async Task<PagedResult<AlertDto>> GetPagedAsync(AlertQueryRequest query)
    {
        var paged = await _alertRepository.GetPagedAsync(query);

        return PagedResult<AlertDto>.Create(
            paged.Items.Select(MapToDto).ToList(),
            paged.TotalCount,
            paged.Page,
            paged.PageSize);
    }

    public async Task<IEnumerable<AlertDto>> GetByZoneIdAsync(Guid zoneId)
    {
        var alerts = await _alertRepository.GetByZoneIdAsync(zoneId);

        return alerts.Select(MapToDto);
    }

    public async Task<IEnumerable<AlertDto>> GetByCustomerIdAsync(Guid customerId)
    {
        var alerts = await _alertRepository.GetByCustomerIdAsync(customerId);

        return alerts.Select(MapToDto);
    }

    public async Task<IEnumerable<AlertDto>> GetByStatusAsync(AlertStatus status)
    {
        var alerts = await _alertRepository.GetByStatusAsync(status);

        return alerts.Select(MapToDto);
    }

    public async Task<IEnumerable<AlertDto>> GetBySeverityAsync(AlertSeverity severity)
    {
        var alerts = await _alertRepository.GetBySeverityAsync(severity);

        return alerts.Select(MapToDto);
    }

    public async Task<AlertDto?> EvaluateHighConsumptionAsync(
        Meter meter,
        decimal consumption,
        DateTime periodStartUtc,
        DateTime periodEndUtc)
    {
        var threshold = await ResolveThresholdAsync(meter.ZoneId);
        if (threshold <= 0 || consumption <= threshold)
            return null;

        var alreadyExists = await _alertRepository.ExistsHighConsumptionAlertAsync(
            meter.Id,
            periodStartUtc,
            periodEndUtc);

        if (alreadyExists)
        {
            _logger.LogInformation(
                "Skipped duplicate HighConsumption alert for meter {MeterNumber} ({MeterId}) in zone {ZoneId}.",
                meter.MeterNumber,
                meter.Id,
                meter.ZoneId);
            return null;
        }

        var severity = DetermineSeverity(consumption, threshold);
        var alert = new Alert
        {
            ZoneId = meter.ZoneId,
            MeterId = meter.Id,
            CustomerId = meter.CustomerId,
            Type = AlertType.HighConsumption,
            Severity = severity,
            Status = AlertStatus.Open
        };

        await _alertRepository.AddAsync(alert);

        _logger.LogWarning(
            "Created HighConsumption alert {AlertId} (Severity={Severity}) for meter {MeterNumber} in zone {ZoneId}: consumption={Consumption:0.00} kWh exceeded threshold={Threshold:0.00} kWh.",
            alert.Id,
            alert.Severity,
            meter.MeterNumber,
            meter.ZoneId,
            consumption,
            threshold);

        alert.Zone = meter.Zone;
        alert.Meter = meter;
        alert.Customer = meter.Customer;
        return MapToDto(alert);
    }

    public async Task<ServiceResult<HighConsumptionEvaluationDto>> EvaluateMeterConsumptionAsync(
        EvaluateHighConsumptionRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole != UserRole.EnterpriseAdmin && actorRole != UserRole.ZoneAdmin)
        {
            return ServiceResult<HighConsumptionEvaluationDto>.Failure(
                "Only EnterpriseAdmin and ZoneAdmin users can evaluate consumption alerts.",
                ServiceErrorType.Forbidden);
        }

        if (request.Consumption <= 0)
        {
            return ServiceResult<HighConsumptionEvaluationDto>.Failure(
                "Consumption must be greater than zero.",
                ServiceErrorType.Validation);
        }

        var meter = await _meterRepository.GetByIdAsync(request.MeterId);
        if (meter is null)
        {
            return ServiceResult<HighConsumptionEvaluationDto>.Failure(
                "Meter not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.ZoneAdmin &&
            (actorZoneId is not Guid adminZoneId || meter.ZoneId != adminZoneId))
        {
            return ServiceResult<HighConsumptionEvaluationDto>.Failure(
                "ZoneAdmins can only evaluate meters in their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        var threshold = await ResolveThresholdAsync(meter.ZoneId);
        var periodStartUtc = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodEndUtc = periodStartUtc.AddMonths(1);

        var createdAlert = await EvaluateHighConsumptionAsync(meter, request.Consumption, periodStartUtc, periodEndUtc);
        var exceeded = threshold > 0 && request.Consumption > threshold;

        if (createdAlert is not null)
        {
            await _auditLogService.LogAsync(actorUserId, "EvaluateHighConsumption", "Alert", "Created");
        }

        var message = !exceeded
            ? $"Consumption ({request.Consumption:0.##} kWh) is within the threshold ({threshold:0.##} kWh)."
            : createdAlert is not null
                ? $"High consumption alert created for meter {meter.MeterNumber} (threshold {threshold:0.##} kWh)."
                : $"Consumption ({request.Consumption:0.##} kWh) exceeded threshold ({threshold:0.##} kWh), but an active/period alert already exists.";

        return ServiceResult<HighConsumptionEvaluationDto>.Success(new HighConsumptionEvaluationDto
        {
            MeterId = meter.Id,
            MeterNumber = meter.MeterNumber,
            Consumption = request.Consumption,
            Threshold = threshold,
            ThresholdExceeded = exceeded,
            AlertCreated = createdAlert is not null,
            Alert = createdAlert,
            Message = message
        });
    }

    private async Task<decimal> ResolveThresholdAsync(Guid zoneId)
    {
        var zoneSettings = await _zoneSettingsRepository.GetByZoneIdAsync(zoneId);
        if (zoneSettings is not null && zoneSettings.HighConsumptionThreshold > 0)
            return zoneSettings.HighConsumptionThreshold;

        return _alertSettings.DefaultHighConsumptionThreshold;
    }

    private static AlertSeverity DetermineSeverity(decimal consumption, decimal threshold)
    {
        if (consumption >= threshold * 2m)
            return AlertSeverity.Critical;

        if (consumption >= threshold * 1.5m)
            return AlertSeverity.High;

        return AlertSeverity.Medium;
    }

    private static AlertDto MapToDto(Alert alert)
    {
        return new AlertDto
        {
            Id = alert.Id,
            ZoneId = alert.ZoneId,
            ZoneName = alert.Zone?.Name,
            MeterId = alert.MeterId,
            MeterNumber = alert.Meter?.MeterNumber,
            CustomerId = alert.CustomerId,
            CustomerName = alert.Customer?.FullName,
            Type = alert.Type,
            Severity = alert.Severity,
            Status = alert.Status,
            CreatedAt = alert.CreatedAt
        };
    }
}
