using MDMS.Application.DTOs.Reports;
using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public record DailyConsumptionAggregate(DateTime Date, decimal TotalConsumption, decimal TotalCost, int Count);

public interface IReportRepository
{
    Task<List<DailyConsumptionAggregate>> GetZoneDailyConsumptionAsync(
        Guid zoneId,
        DateTime? startDate,
        DateTime? endDate);

    Task<int> GetActiveMeterCountByZoneAsync(Guid zoneId);

    Task<List<DailyConsumptionAggregate>> GetMeterDailyConsumptionAsync(
        Guid meterId,
        DateTime? startDate,
        DateTime? endDate);

    Task<(decimal? LatestValue, DateTime? LatestTimestamp, decimal TotalBilledAmount)> GetMeterSummaryAsync(Guid meterId);

    Task<EnterpriseComparisonReportDto> GetEnterpriseComparisonAsync(
        DateTime? startDate,
        DateTime? endDate);

    Task<AuditReportSummaryDto> GetAuditSummaryAsync(
        Guid? zoneId,
        DateTime? startDate,
        DateTime? endDate);

    Task<Bill?> GetBillWithDetailsAsync(Guid billId);
}
