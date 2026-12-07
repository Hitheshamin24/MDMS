using MDMS.Application.Common;
using MDMS.Application.DTOs.AuditLogs;

namespace MDMS.Application.Interfaces;

public interface IAuditLogService
{
    Task<AuditLogDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<AuditLogDto>> GetAllAsync();

    Task<PagedResult<AuditLogDto>> GetPagedAsync(AuditLogQueryRequest query);

    Task<IEnumerable<AuditLogDto>> GetByUserIdAsync(Guid userId);

    Task<IEnumerable<AuditLogDto>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<AuditLogDto>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate);

    Task<IEnumerable<AuditLogDto>> GetByZoneIdAndDateRangeAsync(
        Guid zoneId,
        DateTime startDate,
        DateTime endDate);

    Task LogAsync(Guid? userId, string action, string resource, string status = "Success");
}