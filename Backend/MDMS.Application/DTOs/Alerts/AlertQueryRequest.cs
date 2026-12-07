using MDMS.Application.Common;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Alerts;

public class AlertQueryRequest : BaseQueryRequest
{
    public Guid? ZoneId { get; set; }

    public Guid? CustomerId { get; set; }

    public Guid? MeterId { get; set; }

    public AlertType? Type { get; set; }

    public AlertSeverity? Severity { get; set; }

    public AlertStatus? Status { get; set; }
}
