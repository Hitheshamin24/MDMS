using MDMS.Application.Common;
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

    public async Task<PagedResult<AuditLogDto>> GetPagedAsync(AuditLogQueryRequest query)
    {
        var paged = await _auditLogRepository.GetPagedAsync(query);

        return PagedResult<AuditLogDto>.Create(
            paged.Items.Select(MapToDto).ToList(),
            paged.TotalCount,
            paged.Page,
            paged.PageSize);
    }

    public async Task<IEnumerable<AuditLogDto>> GetByUserIdAsync(Guid userId)
    {
        var logs = await _auditLogRepository.GetByUserIdAsync(userId);

        return logs.Select(MapToDto);
    }

    public async Task<IEnumerable<AuditLogDto>> GetByZoneIdAsync(Guid zoneId)
    {
        var logs = await _auditLogRepository.GetByZoneIdAsync(zoneId);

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

    public async Task<IEnumerable<AuditLogDto>> GetByZoneIdAndDateRangeAsync(
        Guid zoneId,
        DateTime startDate,
        DateTime endDate)
    {
        var logs = await _auditLogRepository.GetByZoneIdAndDateRangeAsync(
            zoneId,
            startDate,
            endDate);

        return logs.Select(MapToDto);
    }

    public async Task LogAsync(
        Guid? userId,
        string action,
        string resource,
        string status = "Success")
    {
        var log = new AuditLog
        {
            UserId = userId,
            Action = action,
            Resource = resource,
            Status = status
        };

        await _auditLogRepository.AddAsync(log);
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