using MDMS.Application.DTOs.AuditLogs;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Reports;

public enum ReportGranularity
{
    Day = 1,
    Week = 2,
    Month = 3,
    Year = 4
}

public class ConsumptionPointDto
{
    public string PeriodLabel { get; set; } = string.Empty;

    public DateTime PeriodStart { get; set; }

    public decimal TotalConsumption { get; set; }

    public decimal TotalCost { get; set; }

    public int ReadingCount { get; set; }
}

public class ZoneConsumptionReportDto
{
    public Guid ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;

    public ReportGranularity Granularity { get; set; }

    public decimal TotalConsumption { get; set; }

    public decimal TotalCost { get; set; }

    public int ActiveMeterCount { get; set; }

    public List<ConsumptionPointDto> Series { get; set; } = new();
}

public class MeterReportDto
{
    public Guid MeterId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public Guid ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;

    public string TariffCategory { get; set; } = string.Empty;

    public MeterStatus Status { get; set; }

    public ReportGranularity Granularity { get; set; }

    public decimal TotalConsumption { get; set; }

    public decimal TotalCost { get; set; }

    public decimal TotalBilledAmount { get; set; }

    public decimal? LatestReadingValue { get; set; }

    public DateTime? LatestReadingTimestamp { get; set; }

    public List<ConsumptionPointDto> Series { get; set; } = new();
}

public class EnterpriseZoneComparisonItemDto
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

public class EnterpriseComparisonReportDto
{
    public decimal TotalConsumption { get; set; }

    public decimal TotalBilledAmount { get; set; }

    public decimal TotalPaidAmount { get; set; }

    public decimal TotalOutstandingAmount { get; set; }

    public List<EnterpriseZoneComparisonItemDto> Zones { get; set; } = new();
}

public class AuditGroupCountDto
{
    public string Key { get; set; } = string.Empty;

    public int Count { get; set; }
}

public class AuditReportSummaryDto
{
    public int TotalEvents { get; set; }

    public int SuccessCount { get; set; }

    public int FailedCount { get; set; }

    public List<AuditGroupCountDto> ByAction { get; set; } = new();

    public List<AuditGroupCountDto> ByResource { get; set; } = new();

    public List<AuditLogDto> RecentLogs { get; set; } = new();
}
