namespace MDMS.Application.DTOs.Alerts;

public class HighConsumptionEvaluationDto
{
    public Guid MeterId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public decimal Consumption { get; set; }

    public decimal Threshold { get; set; }

    public bool ThresholdExceeded { get; set; }

    public bool AlertCreated { get; set; }

    public AlertDto? Alert { get; set; }

    public string Message { get; set; } = string.Empty;
}
