namespace MDMS.Web.Models.DTOs;

public class MeterCommandStatusDto
{
    public Guid CommandId { get; set; }
    public Guid BulkCommandRequestId { get; set; }
    public Guid MeterId { get; set; }
    public string MeterNumber { get; set; } = string.Empty;
    public Guid ZoneId { get; set; }
    public int CommandType { get; set; }
    public int Status { get; set; }
    public string? Result { get; set; }
    public int RetryCount { get; set; }
    public DateTime? ExecutedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
