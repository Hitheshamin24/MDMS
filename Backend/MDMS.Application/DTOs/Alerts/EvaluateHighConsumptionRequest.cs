using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.Alerts;

public class EvaluateHighConsumptionRequest
{
    [Required]
    public Guid MeterId { get; set; }

    [Range(0.01, 100000000, ErrorMessage = "Consumption must be greater than zero.")]
    public decimal Consumption { get; set; }
}
