using MDMS.Domain.Common;
using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public class MeterCommand : BaseEntity
{
    public Guid BulkCommandRequestId { get; set; }

    public BulkCommandRequest BulkCommandRequest { get; set; } = null!;

    public Guid MeterId { get; set; }

    public Meter Meter { get; set; } = null!;

    public MeterCommandType CommandType { get; set; }

    public MeterCommandStatus Status { get; set; } = MeterCommandStatus.Pending;

    public string? Result { get; set; }

    public int RetryCount { get; set; }

    public DateTime? ExecutedAt { get; set; }
}