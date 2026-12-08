using System.ComponentModel.DataAnnotations;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.MeterCommands;

public class BulkMeterCommandRequestDto
{
    [Required]
    [MinLength(1, ErrorMessage = "Select at least one meter.")]
    public List<Guid> MeterIds { get; set; } = new();

    [Required]
    public MeterCommandType CommandType { get; set; }
}
