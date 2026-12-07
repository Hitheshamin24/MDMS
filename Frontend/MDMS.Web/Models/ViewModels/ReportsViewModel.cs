using MDMS.Web.Models.DTOs;

namespace MDMS.Web.Models.ViewModels;

public class ConsumptionPointViewModel
{
    public string PeriodLabel { get; set; } = string.Empty;

    public DateTime PeriodStart { get; set; }

    public decimal TotalConsumption { get; set; }

    public decimal TotalCost { get; set; }

    public int ReadingCount { get; set; }
}

public class ZoneConsumptionReportViewModel
{
    public Guid ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;

    public int Granularity { get; set; }

    public decimal TotalConsumption { get; set; }

    public decimal TotalCost { get; set; }

    public int ActiveMeterCount { get; set; }

    public List<ConsumptionPointViewModel> Series { get; set; } = new();
}

public class MeterReportViewModel
{
    public Guid MeterId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public Guid ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;

    public string TariffCategory { get; set; } = string.Empty;

    public int Status { get; set; }

    public int Granularity { get; set; }

    public decimal TotalConsumption { get; set; }

    public decimal TotalCost { get; set; }

    public decimal TotalBilledAmount { get; set; }

    public decimal? LatestReadingValue { get; set; }

    public DateTime? LatestReadingTimestamp { get; set; }

    public List<ConsumptionPointViewModel> Series { get; set; } = new();
}

public class EnterpriseZoneComparisonItemViewModel
{
    public Guid ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public int ActiveMeters { get; set; }

    public int InactiveMeters { get; set; }

    public decimal TotalConsumption { get; set; }

    public decimal TotalBilledAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal PendingOrOverdueAmount { get; set; }

    public int AlertCount { get; set; }
}

public class EnterpriseComparisonReportViewModel
{
    public decimal TotalConsumption { get; set; }

    public decimal TotalBilledAmount { get; set; }

    public decimal TotalPaidAmount { get; set; }

    public decimal TotalOutstandingAmount { get; set; }

    public List<EnterpriseZoneComparisonItemViewModel> Zones { get; set; } = new();
}

public class AuditGroupCountViewModel
{
    public string Key { get; set; } = string.Empty;

    public int Count { get; set; }
}

public class AuditReportSummaryViewModel
{
    public int TotalEvents { get; set; }

    public int SuccessCount { get; set; }

    public int FailedCount { get; set; }

    public List<AuditGroupCountViewModel> ByAction { get; set; } = new();

    public List<AuditGroupCountViewModel> ByResource { get; set; } = new();

    public List<AuditLogDto> RecentLogs { get; set; } = new();
}

public class ReportsDashboardViewModel
{
    public string Granularity { get; set; } = "Month";

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public Guid? SelectedZoneId { get; set; }

    public Guid? SelectedMeterId { get; set; }

    public List<ZoneDto> Zones { get; set; } = new();

    public List<MeterDto> Meters { get; set; } = new();

    public ZoneConsumptionReportViewModel? ZoneReport { get; set; }

    public MeterReportViewModel? MeterReport { get; set; }

    public EnterpriseComparisonReportViewModel? EnterpriseComparison { get; set; }

    public AuditReportSummaryViewModel? AuditSummary { get; set; }
}
