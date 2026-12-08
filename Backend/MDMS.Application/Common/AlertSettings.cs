namespace MDMS.Application.Common;

public class AlertSettings
{
    public const string SectionName = "Alerts";

    public decimal DefaultHighConsumptionThreshold { get; set; } = 300m;
}
