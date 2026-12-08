using MDMS.Application.Common;
using MDMS.Application.DTOs.MeterCommands;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IBulkMeterCommandService
{
    Task<ServiceResult<BulkMeterCommandResponseDto>> CreateBulkCommandAsync(
        BulkMeterCommandRequestDto request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<List<BulkCommandRequestStatusDto>>> GetRequestsAsync(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<BulkCommandRequestStatusDto>> GetRequestStatusAsync(
        Guid requestId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<List<MeterCommandStatusDto>>> GetRequestCommandsAsync(
        Guid requestId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}
