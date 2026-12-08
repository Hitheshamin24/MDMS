using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.MeterCommands;

public class MeterCommandMessage
{
    public Guid CommandId { get; set; }

    public Guid BulkCommandRequestId { get; set; }

    public Guid MeterId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public Guid ZoneId { get; set; }

    public MeterCommandType CommandType { get; set; }

    public Guid RequestedBy { get; set; }

    public DateTime RequestedAtUtc { get; set; }
}
