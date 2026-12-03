using MDMS.Application.DTOs.AuditLogs;

namespace MDMS.Application.Interfaces;

public interface IAuditLogService
{
    Task<AuditLogDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<AuditLogDto>> GetAllAsync();

    Task<IEnumerable<AuditLogDto>> GetByUserIdAsync(Guid userId);

    Task<IEnumerable<AuditLogDto>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate);
}