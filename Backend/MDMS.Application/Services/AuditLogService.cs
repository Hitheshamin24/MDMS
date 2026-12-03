using MDMS.Application.DTOs.AuditLogs;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;

namespace MDMS.Application.Services;

public class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _auditLogRepository;

    public AuditLogService(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<AuditLogDto?> GetByIdAsync(Guid id)
    {
        var log = await _auditLogRepository.GetByIdAsync(id);

        return log is null ? null : MapToDto(log);
    }

    public async Task<IEnumerable<AuditLogDto>> GetAllAsync()
    {
        var logs = await _auditLogRepository.GetAllAsync();

        return logs.Select(MapToDto);
    }

    public async Task<IEnumerable<AuditLogDto>> GetByUserIdAsync(Guid userId)
    {
        var logs = await _auditLogRepository.GetByUserIdAsync(userId);

        return logs.Select(MapToDto);
    }

    public async Task<IEnumerable<AuditLogDto>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate)
    {
        var logs = await _auditLogRepository.GetByDateRangeAsync(
            startDate,
            endDate);

        return logs.Select(MapToDto);
    }

    private static AuditLogDto MapToDto(AuditLog log)
    {
        return new AuditLogDto
        {
            Id = log.Id,
            UserId = log.UserId,
            UserName = log.User?.FullName,
            Action = log.Action,
            Resource = log.Resource,
            Status = log.Status,
            CreatedAt = log.CreatedAt
        };
    }
}