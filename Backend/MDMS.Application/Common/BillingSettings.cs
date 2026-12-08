namespace MDMS.Application.Common;

public class BillingSettings
{
    public const string SectionName = "Billing";

    public decimal FixedTariffPerKwh { get; set; } = 6.5m;

    public int DueDaysAfterBillingMonth { get; set; } = 14;
}
