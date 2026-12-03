using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IAuditLogRepository
{
    Task<AuditLog?> GetByIdAsync(Guid id);

    Task<IEnumerable<AuditLog>> GetAllAsync();

    Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId);

    Task<IEnumerable<AuditLog>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate);
}