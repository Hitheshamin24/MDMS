using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.MeterCommands;

public class MeterCommandStatusDto
{
    public Guid CommandId { get; set; }

    public Guid BulkCommandRequestId { get; set; }

    public Guid MeterId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public Guid ZoneId { get; set; }

    public MeterCommandType CommandType { get; set; }

    public MeterCommandStatus Status { get; set; }

    public string? Result { get; set; }

    public int RetryCount { get; set; }

    public DateTime? ExecutedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
