using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Alerts;

public class AlertDto
{
    public Guid Id { get; set; }

    public Guid ZoneId { get; set; }

    public string? ZoneName { get; set; }

    public Guid? MeterId { get; set; }

    public string? MeterNumber { get; set; }

    public Guid? CustomerId { get; set; }

    public string? CustomerName { get; set; }

    public AlertType Type { get; set; }

    public AlertSeverity Severity { get; set; }

    public AlertStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }
}