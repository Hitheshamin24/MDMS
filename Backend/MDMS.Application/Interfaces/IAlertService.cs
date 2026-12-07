using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IAlertService
{
    Task<AlertDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<AlertDto>> GetAllAsync();

    Task<PagedResult<AlertDto>> GetPagedAsync(AlertQueryRequest query);

    Task<IEnumerable<AlertDto>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<AlertDto>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<AlertDto>> GetByStatusAsync(AlertStatus status);

    Task<IEnumerable<AlertDto>> GetBySeverityAsync(AlertSeverity severity);
}