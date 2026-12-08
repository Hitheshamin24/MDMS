using MDMS.Domain.Common;
using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public class MeterReading : BaseEntity
{
    public Guid MeterId { get; set; }
    public decimal ReadingValue { get; set; }
    public DateTime ReadingTimeStamp { get; set; }
    public ReadingSource Source { get; set; }
    public string? Notes { get; set; }

    public Meter Meter { get; set; } = null!; 
}