using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IAlertRepository
{
    Task<Alert?> GetByIdAsync(Guid id);

    Task<IEnumerable<Alert>> GetAllAsync();

    Task<PagedResult<Alert>> GetPagedAsync(AlertQueryRequest query);

    Task<IEnumerable<Alert>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<Alert>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<Alert>> GetByStatusAsync(AlertStatus status);

    Task<IEnumerable<Alert>> GetBySeverityAsync(AlertSeverity severity);

    Task<bool> ExistsHighConsumptionAlertAsync(Guid meterId, DateTime periodStartUtc, DateTime periodEndUtc);

    Task AddAsync(Alert alert);
}