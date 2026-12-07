using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class AlertService : IAlertService
{
    private readonly IAlertRepository _alertRepository;

    public AlertService(IAlertRepository alertRepository)
    {
        _alertRepository = alertRepository;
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
            Status = alert.Status
        };
    }
}