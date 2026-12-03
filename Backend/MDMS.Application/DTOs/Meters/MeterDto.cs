using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Meters;

public class MeterDto
{
    public Guid Id { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public string? CustomerName { get; set; }

    public Guid ZoneId { get; set; }

    public string? ZoneName { get; set; }

    public MeterStatus Status { get; set; }

    public DateTime InstalledDate { get; set; }

    public string TariffCategory { get; set; } = string.Empty;
}