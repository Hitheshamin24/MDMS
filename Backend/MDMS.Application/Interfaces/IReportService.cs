using MDMS.Application.Common;
using MDMS.Application.DTOs.Reports;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IReportService
{
    Task<ServiceResult<ZoneConsumptionReportDto>> GetZoneConsumptionReportAsync(
        Guid zoneId,
        ReportGranularity granularity,
        DateTime? startDate,
        DateTime? endDate,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<MeterReportDto>> GetMeterReportAsync(
        Guid meterId,
        ReportGranularity granularity,
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<EnterpriseComparisonReportDto>> GetEnterpriseComparisonAsync(
        DateTime? startDate,
        DateTime? endDate,
        UserRole actorRole);

    Task<ServiceResult<AuditReportSummaryDto>> GetAuditReportAsync(
        Guid? zoneId,
        DateTime? startDate,
        DateTime? endDate,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<byte[]>> ExportZoneConsumptionCsvAsync(
        Guid zoneId,
        ReportGranularity granularity,
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<byte[]>> ExportMeterReportCsvAsync(
        Guid meterId,
        ReportGranularity granularity,
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<byte[]>> ExportEnterpriseComparisonCsvAsync(
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole);

    Task<ServiceResult<byte[]>> ExportAuditReportCsvAsync(
        Guid? zoneId,
        DateTime? startDate,
        DateTime? endDate,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<(byte[] PdfBytes, string FileName)>> GenerateBillPdfAsync(
        Guid billId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}
