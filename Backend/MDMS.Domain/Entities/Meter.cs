using MDMS.Domain.Common;
using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public class Meter : BaseEntity
{
    public string MeterNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Guid ZoneId { get; set; }
    public MeterStatus Status { get; set; } = MeterStatus.Active;
    public DateTime InstalledDate { get; set; }
    public string TariffCategory { get; set; } = string.Empty;
    public User Customer { get; set; } = null!;
    public Zone Zone { get; set; } = null!;
    public ICollection<MeterReading> MeterReadings { get; set; }
        = new List<MeterReading>();

    public ICollection<Bill> Bills { get; set; } = new List<Bill>();
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
}