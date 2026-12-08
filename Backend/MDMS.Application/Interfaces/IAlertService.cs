using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Domain.Entities;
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

    Task<AlertDto?> EvaluateHighConsumptionAsync(
        Meter meter,
        decimal consumption,
        DateTime periodStartUtc,
        DateTime periodEndUtc);

    Task<ServiceResult<HighConsumptionEvaluationDto>> EvaluateMeterConsumptionAsync(
        EvaluateHighConsumptionRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}