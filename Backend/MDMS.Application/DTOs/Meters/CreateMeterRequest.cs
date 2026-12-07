using System.ComponentModel.DataAnnotations;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Meters;

public class CreateMeterRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string MeterNumber { get; set; } = string.Empty;

    [Required]
    public Guid CustomerId { get; set; }

    public Guid? ZoneId { get; set; }

    [Required]
    public DateTime InstalledDate { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string TariffCategory { get; set; } = string.Empty;

    public MeterStatus Status { get; set; } = MeterStatus.Active;
}
