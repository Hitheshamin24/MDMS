using MDMS.Domain.Common;
using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public class Alert : BaseEntity
{
    public Guid ZoneId { get; set; }

    public Guid? MeterId { get; set; }

    public Guid? CustomerId { get; set; }

    public AlertType Type { get; set; }

    public AlertSeverity Severity { get; set; }

    public AlertStatus Status { get; set; } = AlertStatus.Open;

    // Navigation properties
    public Zone Zone { get; set; } = null!;

    public Meter? Meter { get; set; }

    public User? Customer { get; set; }
}