using System.Globalization;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Reports;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class ReportService : IReportService
{
    private readonly IReportRepository _reportRepository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IMeterRepository _meterRepository;
    private readonly IEnterpriseSettingsRepository _enterpriseSettingsRepository;
    private readonly IAuditLogService _auditLogService;

    public ReportService(
        IReportRepository reportRepository,
        IZoneRepository zoneRepository,
        IMeterRepository meterRepository,
        IEnterpriseSettingsRepository enterpriseSettingsRepository,
        IAuditLogService auditLogService)
    {
        _reportRepository = reportRepository;
        _zoneRepository = zoneRepository;
        _meterRepository = meterRepository;
        _enterpriseSettingsRepository = enterpriseSettingsRepository;
        _auditLogService = auditLogService;
    }

    public async Task<ServiceResult<ZoneConsumptionReportDto>> GetZoneConsumptionReportAsync(
        Guid zoneId,
        ReportGranularity granularity,
        DateTime? startDate,
        DateTime? endDate,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<ZoneConsumptionReportDto>.Failure(
                "Customers cannot access zone consumption reports.",
                ServiceErrorType.Forbidden);
        }

        if (actorRole == UserRole.ZoneAdmin && (!actorZoneId.HasValue || actorZoneId.Value != zoneId))
        {
            return ServiceResult<ZoneConsumptionReportDto>.Failure(
                "ZoneAdmins can only access reports for their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
        {
            return ServiceResult<ZoneConsumptionReportDto>.Failure(
                "Start date cannot be later than end date.",
                ServiceErrorType.Validation);
        }

        var zone = await _zoneRepository.GetByIdAsync(zoneId);
        if (zone is null)
        {
            return ServiceResult<ZoneConsumptionReportDto>.Failure(
                "Zone not found.",
                ServiceErrorType.NotFound);
        }

        var daily = await _reportRepository.GetZoneDailyConsumptionAsync(zoneId, startDate, endDate);
        var activeMeters = await _reportRepository.GetActiveMeterCountByZoneAsync(zoneId);
        var series = AggregateSeries(daily, granularity);

        return ServiceResult<ZoneConsumptionReportDto>.Success(new ZoneConsumptionReportDto
        {
            ZoneId = zone.Id,
            ZoneName = zone.Name,
            Granularity = granularity,
            TotalConsumption = Math.Round(series.Sum(s => s.TotalConsumption), 2),
            TotalCost = Math.Round(series.Sum(s => s.TotalCost), 2),
            ActiveMeterCount = activeMeters,
            Series = series
        });
    }

    public async Task<ServiceResult<MeterReportDto>> GetMeterReportAsync(
        Guid meterId,
        ReportGranularity granularity,
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
        {
            return ServiceResult<MeterReportDto>.Failure(
                "Start date cannot be later than end date.",
                ServiceErrorType.Validation);
        }

        var meter = await _meterRepository.GetByIdAsync(meterId);
        if (meter is null)
        {
            return ServiceResult<MeterReportDto>.Failure(
                "Meter not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.ZoneAdmin && (!actorZoneId.HasValue || meter.ZoneId != actorZoneId.Value))
        {
            return ServiceResult<MeterReportDto>.Failure(
                "ZoneAdmins can only access reports for meters in their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        if (actorRole == UserRole.Customer && actorUserId != meter.CustomerId)
        {
            return ServiceResult<MeterReportDto>.Failure(
                "Customers can only access reports for their own meters.",
                ServiceErrorType.Forbidden);
        }

        var daily = await _reportRepository.GetMeterDailyConsumptionAsync(meterId, startDate, endDate);
        var summary = await _reportRepository.GetMeterSummaryAsync(meterId);
        var series = AggregateSeries(daily, granularity);

        return ServiceResult<MeterReportDto>.Success(new MeterReportDto
        {
            MeterId = meter.Id,
            MeterNumber = meter.MeterNumber,
            CustomerId = meter.CustomerId,
            CustomerName = meter.Customer?.FullName ?? string.Empty,
            ZoneId = meter.ZoneId,
            ZoneName = meter.Zone?.Name ?? string.Empty,
            TariffCategory = meter.TariffCategory,
            Status = meter.Status,
            Granularity = granularity,
            TotalConsumption = Math.Round(series.Sum(s => s.TotalConsumption), 2),
            TotalCost = Math.Round(series.Sum(s => s.TotalCost), 2),
            TotalBilledAmount = Math.Round(summary.TotalBilledAmount, 2),
            LatestReadingValue = summary.LatestValue,
            LatestReadingTimestamp = summary.LatestTimestamp,
            Series = series
        });
    }

    public async Task<ServiceResult<EnterpriseComparisonReportDto>> GetEnterpriseComparisonAsync(
        DateTime? startDate,
        DateTime? endDate,
        UserRole actorRole)
    {
        if (actorRole != UserRole.EnterpriseAdmin)
        {
            return ServiceResult<EnterpriseComparisonReportDto>.Failure(
                "Only EnterpriseAdmins can access enterprise comparison reports.",
                ServiceErrorType.Forbidden);
        }

        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
        {
            return ServiceResult<EnterpriseComparisonReportDto>.Failure(
                "Start date cannot be later than end date.",
                ServiceErrorType.Validation);
        }

        var report = await _reportRepository.GetEnterpriseComparisonAsync(startDate, endDate);
        return ServiceResult<EnterpriseComparisonReportDto>.Success(report);
    }

    public async Task<ServiceResult<AuditReportSummaryDto>> GetAuditReportAsync(
        Guid? zoneId,
        DateTime? startDate,
        DateTime? endDate,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<AuditReportSummaryDto>.Failure(
                "Customers cannot access audit reports.",
                ServiceErrorType.Forbidden);
        }

        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
        {
            return ServiceResult<AuditReportSummaryDto>.Failure(
                "Start date cannot be later than end date.",
                ServiceErrorType.Validation);
        }

        var scopedZoneId = zoneId;
        if (actorRole == UserRole.ZoneAdmin)
        {
            if (!actorZoneId.HasValue)
            {
                return ServiceResult<AuditReportSummaryDto>.Failure(
                    "ZoneAdmin must be assigned to a zone.",
                    ServiceErrorType.Forbidden);
            }

            if (zoneId.HasValue && zoneId.Value != actorZoneId.Value)
            {
                return ServiceResult<AuditReportSummaryDto>.Failure(
                    "ZoneAdmins can only access audit reports for their own zone.",
                    ServiceErrorType.Forbidden);
            }

            scopedZoneId = actorZoneId.Value;
        }

        var report = await _reportRepository.GetAuditSummaryAsync(scopedZoneId, startDate, endDate);
        return ServiceResult<AuditReportSummaryDto>.Success(report);
    }

    public async Task<ServiceResult<byte[]>> ExportZoneConsumptionCsvAsync(
        Guid zoneId,
        ReportGranularity granularity,
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var reportResult = await GetZoneConsumptionReportAsync(
            zoneId, granularity, startDate, endDate, actorRole, actorZoneId);

        if (!reportResult.Succeeded)
            return ServiceResult<byte[]>.Failure(reportResult.ErrorMessage!, reportResult.ErrorType);

        var bytes = WriteConsumptionSeriesCsv(reportResult.Data!.Series);
        await _auditLogService.LogAsync(actorUserId, "ExportReport", "ZoneConsumption", "Success");
        return ServiceResult<byte[]>.Success(bytes);
    }

    public async Task<ServiceResult<byte[]>> ExportMeterReportCsvAsync(
        Guid meterId,
        ReportGranularity granularity,
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var reportResult = await GetMeterReportAsync(
            meterId, granularity, startDate, endDate, actorUserId, actorRole, actorZoneId);

        if (!reportResult.Succeeded)
            return ServiceResult<byte[]>.Failure(reportResult.ErrorMessage!, reportResult.ErrorType);

        var bytes = WriteConsumptionSeriesCsv(reportResult.Data!.Series);
        await _auditLogService.LogAsync(actorUserId, "ExportReport", "MeterReport", "Success");
        return ServiceResult<byte[]>.Success(bytes);
    }

    public async Task<ServiceResult<byte[]>> ExportEnterpriseComparisonCsvAsync(
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole)
    {
        var reportResult = await GetEnterpriseComparisonAsync(startDate, endDate, actorRole);
        if (!reportResult.Succeeded)
            return ServiceResult<byte[]>.Failure(reportResult.ErrorMessage!, reportResult.ErrorType);

        var bytes = CsvHelper.Write(
            ["ZoneId", "ZoneName", "Location", "ActiveMeters", "InactiveMeters", "TotalConsumption", "TotalBilledAmount", "PaidAmount", "PendingOrOverdueAmount", "AlertCount"],
            reportResult.Data!.Zones,
            z =>
            [
                z.ZoneId.ToString(),
                z.ZoneName,
                z.Location,
                z.ActiveMeters.ToString(CultureInfo.InvariantCulture),
                z.InactiveMeters.ToString(CultureInfo.InvariantCulture),
                z.TotalConsumption.ToString("F2", CultureInfo.InvariantCulture),
                z.TotalBilledAmount.ToString("F2", CultureInfo.InvariantCulture),
                z.PaidAmount.ToString("F2", CultureInfo.InvariantCulture),
                z.PendingOrOverdueAmount.ToString("F2", CultureInfo.InvariantCulture),
                z.AlertCount.ToString(CultureInfo.InvariantCulture)
            ]);

        await _auditLogService.LogAsync(actorUserId, "ExportReport", "EnterpriseComparison", "Success");
        return ServiceResult<byte[]>.Success(bytes);
    }

    public async Task<ServiceResult<byte[]>> ExportAuditReportCsvAsync(
        Guid? zoneId,
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var reportResult = await GetAuditReportAsync(zoneId, startDate, endDate, actorRole, actorZoneId);
        if (!reportResult.Succeeded)
            return ServiceResult<byte[]>.Failure(reportResult.ErrorMessage!, reportResult.ErrorType);

        var bytes = CsvHelper.Write(
            ["Id", "UserId", "UserName", "Action", "Resource", "Status", "CreatedAtUtc"],
            reportResult.Data!.RecentLogs,
            l =>
            [
                l.Id.ToString(),
                l.UserId?.ToString(),
                l.UserName,
                l.Action,
                l.Resource,
                l.Status,
                l.CreatedAt.ToString("O", CultureInfo.InvariantCulture)
            ]);

        await _auditLogService.LogAsync(actorUserId, "ExportReport", "AuditReport", "Success");
        return ServiceResult<byte[]>.Success(bytes);
    }

    public async Task<ServiceResult<(byte[] PdfBytes, string FileName)>> GenerateBillPdfAsync(
        Guid billId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var bill = await _reportRepository.GetBillWithDetailsAsync(billId);
        if (bill is null)
        {
            return ServiceResult<(byte[], string)>.Failure(
                "Bill not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.ZoneAdmin && (!actorZoneId.HasValue || bill.Meter.ZoneId != actorZoneId.Value))
        {
            return ServiceResult<(byte[], string)>.Failure(
                "ZoneAdmins can only download bill PDFs within their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        if (actorRole == UserRole.Customer && actorUserId != bill.CustomerId)
        {
            return ServiceResult<(byte[], string)>.Failure(
                "Customers can only download their own bill PDFs.",
                ServiceErrorType.Forbidden);
        }

        var settings = await _enterpriseSettingsRepository.GetAsync();
        var currency = string.IsNullOrWhiteSpace(settings?.Currency) ? "INR" : settings.Currency;
        var pdfBytes = BillPdfGenerator.Generate(bill, currency);
        var fileName = $"bill-{bill.Meter.MeterNumber}-{bill.BillingMonth:yyyy-MM}.pdf";

        await _auditLogService.LogAsync(actorUserId, "ExportPdf", "Bill", "Success");
        return ServiceResult<(byte[], string)>.Success((pdfBytes, fileName));
    }

    private static byte[] WriteConsumptionSeriesCsv(IEnumerable<ConsumptionPointDto> series)
    {
        return CsvHelper.Write(
            ["Period", "PeriodStartUtc", "TotalConsumption", "TotalCost", "ReadingCount"],
            series,
            p =>
            [
                p.PeriodLabel,
                p.PeriodStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                p.TotalConsumption.ToString("F2", CultureInfo.InvariantCulture),
                p.TotalCost.ToString("F2", CultureInfo.InvariantCulture),
                p.ReadingCount.ToString(CultureInfo.InvariantCulture)
            ]);
    }

    private static List<ConsumptionPointDto> AggregateSeries(
        List<DailyConsumptionAggregate> daily,
        ReportGranularity granularity)
    {
        return daily
            .GroupBy(d => GetBucketStart(d.Date, granularity))
            .OrderBy(g => g.Key)
            .Select(g => new ConsumptionPointDto
            {
                PeriodStart = g.Key,
                PeriodLabel = FormatBucketLabel(g.Key, granularity),
                TotalConsumption = Math.Round(g.Sum(x => x.TotalConsumption), 2),
                TotalCost = Math.Round(g.Sum(x => x.TotalCost), 2),
                ReadingCount = g.Sum(x => x.Count)
            })
            .ToList();
    }

    private static DateTime GetBucketStart(DateTime date, ReportGranularity granularity)
    {
        return granularity switch
        {
            ReportGranularity.Day => date.Date,
            ReportGranularity.Week => StartOfIsoWeek(date.Date),
            ReportGranularity.Month => new DateTime(date.Year, date.Month, 1, 0, 0, 0, DateTimeKind.Utc),
            ReportGranularity.Year => new DateTime(date.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            _ => date.Date
        };
    }

    private static DateTime StartOfIsoWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return DateTime.SpecifyKind(date.AddDays(-diff).Date, DateTimeKind.Utc);
    }

    private static string FormatBucketLabel(DateTime bucketStart, ReportGranularity granularity)
    {
        return granularity switch
        {
            ReportGranularity.Day => bucketStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ReportGranularity.Week => $"W{ISOWeek.GetWeekOfYear(bucketStart):D2} {ISOWeek.GetYear(bucketStart)}",
            ReportGranularity.Month => bucketStart.ToString("MMM yyyy", CultureInfo.InvariantCulture),
            ReportGranularity.Year => bucketStart.ToString("yyyy", CultureInfo.InvariantCulture),
            _ => bucketStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };
    }
}
