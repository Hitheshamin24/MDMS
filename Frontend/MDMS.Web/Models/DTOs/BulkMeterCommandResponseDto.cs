namespace MDMS.Web.Models.DTOs;

public class BulkMeterCommandResponseDto
{
    public Guid RequestId { get; set; }
    public int CommandType { get; set; }
    public int TotalMeters { get; set; }
    public int PendingCount { get; set; }
    public int QueuedCount { get; set; }
    public string Message { get; set; } = string.Empty;
}
