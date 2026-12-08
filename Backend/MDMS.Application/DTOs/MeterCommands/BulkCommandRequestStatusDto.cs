using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.MeterCommands;

public class BulkCommandRequestStatusDto
{
    public Guid RequestId { get; set; }

    public MeterCommandType CommandType { get; set; }

    public Guid RequestedBy { get; set; }

    public string? RequestedByName { get; set; }

    public int TotalMeters { get; set; }

    public int PendingCount { get; set; }

    public int QueuedCount { get; set; }

    public int ProcessingCount { get; set; }

    public int SucceededCount { get; set; }

    public int FailedCount { get; set; }

    public string OverallStatus { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
