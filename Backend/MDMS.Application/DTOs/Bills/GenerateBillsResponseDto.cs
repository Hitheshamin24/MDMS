using MDMS.Application.DTOs.Bills;

namespace MDMS.Application.DTOs.Bills;

public class GenerateBillsResponseDto
{
    public DateTime BillingMonth { get; set; }

    public decimal TariffPerKwh { get; set; }

    public int GeneratedCount { get; set; }

    public int SkippedDuplicateCount { get; set; }

    public int SkippedNoReadingsCount { get; set; }

    public List<BillDto> GeneratedBills { get; set; } = new();

    public string Message { get; set; } = string.Empty;
}
