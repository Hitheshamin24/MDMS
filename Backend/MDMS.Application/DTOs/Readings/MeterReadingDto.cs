using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Readings;

public class MeterReadingDto
{
    public Guid Id { get; set; }

    public Guid MeterId { get; set; }

    public string? MeterNumber { get; set; }

    public decimal ReadingValue { get; set; }

    public DateTime ReadingTimestamp { get; set; }

    public ReadingSource Source { get; set; }

    public string? Notes { get; set; }
}