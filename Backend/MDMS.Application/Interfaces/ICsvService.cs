using MDMS.Application.Common;
using MDMS.Application.DTOs.Csv;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface ICsvService
{
    Task<ServiceResult<CsvImportResult<CustomerCsvRowDto>>> PreviewCustomersAsync(
        Stream csvStream,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<CsvImportResult<CustomerCsvRowDto>>> ImportCustomersAsync(
        Stream csvStream,
        bool sendPasswordSetupEmails,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<CsvImportResult<MeterCsvRowDto>>> PreviewMetersAsync(
        Stream csvStream,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<CsvImportResult<MeterCsvRowDto>>> ImportMetersAsync(
        Stream csvStream,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<byte[]>> ExportCustomersAsync(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId,
        Guid? filterZoneId = null);

    Task<ServiceResult<byte[]>> ExportMetersAsync(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId,
        Guid? filterZoneId = null);

    Task<ServiceResult<BulkDeactivateResult>> BulkDeactivateCustomersAsync(
        IReadOnlyList<Guid> customerIds,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<BulkDeactivateResult>> BulkDeactivateMetersAsync(
        IReadOnlyList<Guid> meterIds,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<BulkDeactivateResult>> BulkDeactivateCustomersFromCsvAsync(
        Stream csvStream,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<BulkDeactivateResult>> BulkDeactivateMetersFromCsvAsync(
        Stream csvStream,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}
