
namespace MDMS.Web.Models.DTOs;

public class MeterReadingDto
{
    public Guid Id { get; set; }

    public Guid MeterId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public decimal ReadingValue { get; set; }

    public DateTime ReadingTimestamp { get; set; }

    public int Source { get; set; }

    public string? Notes { get; set; }
}
