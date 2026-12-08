using MDMS.Application.Common;
using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MDMS.Application.Services;

public class BulkMeterCommandService : IBulkMeterCommandService
{
    private readonly IBulkMeterCommandRepository _commandRepository;
    private readonly IMeterCommandPublisher _commandPublisher;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<BulkMeterCommandService> _logger;

    public BulkMeterCommandService(
        IBulkMeterCommandRepository commandRepository,
        IMeterCommandPublisher commandPublisher,
        IAuditLogService auditLogService,
        ILogger<BulkMeterCommandService> logger)
    {
        _commandRepository = commandRepository;
        _commandPublisher = commandPublisher;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    public async Task<ServiceResult<BulkMeterCommandResponseDto>> CreateBulkCommandAsync(
        BulkMeterCommandRequestDto request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var accessError = ValidateAdminAccess<BulkMeterCommandResponseDto>(actorUserId, actorRole, actorZoneId);
        if (accessError is not null)
            return accessError;

        if (!Enum.IsDefined(typeof(MeterCommandType), request.CommandType))
        {
            return ServiceResult<BulkMeterCommandResponseDto>.Failure(
                "Invalid meter command type. Supported types are PingMeter and RequestLatestReading.",
                ServiceErrorType.Validation);
        }

        if (request.MeterIds is null || request.MeterIds.Count == 0)
        {
            return ServiceResult<BulkMeterCommandResponseDto>.Failure(
                "At least one meter must be selected.",
                ServiceErrorType.Validation);
        }

        if (request.MeterIds.Any(id => id == Guid.Empty))
        {
            return ServiceResult<BulkMeterCommandResponseDto>.Failure(
                "MeterIds cannot contain an empty GUID.",
                ServiceErrorType.Validation);
        }

        if (request.MeterIds.Distinct().Count() != request.MeterIds.Count)
        {
            return ServiceResult<BulkMeterCommandResponseDto>.Failure(
                "Duplicate meter IDs are not allowed in a bulk command request.",
                ServiceErrorType.Validation);
        }

        var meters = await _commandRepository.GetMetersByIdsAsync(request.MeterIds);
        if (meters.Count != request.MeterIds.Count)
        {
            var foundIds = meters.Select(m => m.Id).ToHashSet();
            var missingIds = request.MeterIds.Where(id => !foundIds.Contains(id)).ToList();

            return ServiceResult<BulkMeterCommandResponseDto>.Failure(
                $"One or more selected meters were not found: {string.Join(", ", missingIds)}.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.ZoneAdmin && meters.Any(m => m.ZoneId != actorZoneId!.Value))
        {
            return ServiceResult<BulkMeterCommandResponseDto>.Failure(
                "ZoneAdmins can only issue bulk commands for meters in their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        var bulkRequest = new BulkCommandRequest
        {
            CommandType = request.CommandType,
            RequestedBy = actorUserId!.Value,
            TotalMeters = meters.Count,
            SucceededCount = 0,
            FailedCount = 0,
            Commands = meters.Select(meter => new MeterCommand
            {
                MeterId = meter.Id,
                CommandType = request.CommandType,
                Status = MeterCommandStatus.Pending,
                RetryCount = 0
            }).ToList()
        };

        await _commandRepository.AddRequestAsync(bulkRequest);
        await _auditLogService.LogAsync(actorUserId, "Create", "BulkCommandRequest", "Success");

        var metersById = meters.ToDictionary(m => m.Id);
        var messages = bulkRequest.Commands.Select(cmd =>
        {
            var meter = metersById[cmd.MeterId];
            return new MeterCommandMessage
            {
                CommandId = cmd.Id,
                BulkCommandRequestId = bulkRequest.Id,
                MeterId = cmd.MeterId,
                MeterNumber = meter.MeterNumber,
                ZoneId = meter.ZoneId,
                CommandType = cmd.CommandType,
                RequestedBy = bulkRequest.RequestedBy,
                RequestedAtUtc = bulkRequest.CreatedAt
            };
        }).ToList();

        var queuedCount = 0;
        var publishFailed = false;

        try
        {
            var publishedIds = await _commandPublisher.PublishCommandsAsync(messages);
            if (publishedIds.Count > 0)
            {
                await _commandRepository.MarkCommandsQueuedAsync(publishedIds);
                queuedCount = publishedIds.Count;
            }
        }
        catch (Exception ex)
        {
            publishFailed = true;
            _logger.LogError(
                ex,
                "Bulk command request {RequestId} was persisted as Pending, but publishing to RabbitMQ failed.",
                bulkRequest.Id);
        }

        var pendingCount = bulkRequest.TotalMeters - queuedCount;

        _logger.LogInformation(
            "Processed bulk meter command request {RequestId} of type {CommandType}: Total={TotalMeters}, Queued={QueuedCount}, Pending={PendingCount}, User={UserId}.",
            bulkRequest.Id,
            bulkRequest.CommandType,
            bulkRequest.TotalMeters,
            queuedCount,
            pendingCount,
            actorUserId);

        var responseMessage = publishFailed
            ? $"Bulk command request saved for {bulkRequest.TotalMeters} meter(s) as Pending, but RabbitMQ publishing failed."
            : $"Bulk command request created for {bulkRequest.TotalMeters} meter(s) and queued to RabbitMQ.";

        return ServiceResult<BulkMeterCommandResponseDto>.Success(new BulkMeterCommandResponseDto
        {
            RequestId = bulkRequest.Id,
            CommandType = bulkRequest.CommandType,
            TotalMeters = bulkRequest.TotalMeters,
            PendingCount = pendingCount,
            QueuedCount = queuedCount,
            Message = responseMessage
        });
    }

    public async Task<ServiceResult<List<BulkCommandRequestStatusDto>>> GetRequestsAsync(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var accessError = ValidateAdminAccess<List<BulkCommandRequestStatusDto>>(actorUserId, actorRole, actorZoneId);
        if (accessError is not null)
            return accessError;

        var zoneFilter = actorRole == UserRole.ZoneAdmin ? actorZoneId : null;
        var requests = await _commandRepository.GetRequestsAsync(zoneFilter);

        return ServiceResult<List<BulkCommandRequestStatusDto>>.Success(
            requests.Select(MapRequestStatusDto).ToList());
    }

    public async Task<ServiceResult<BulkCommandRequestStatusDto>> GetRequestStatusAsync(
        Guid requestId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var accessError = ValidateAdminAccess<BulkCommandRequestStatusDto>(actorUserId, actorRole, actorZoneId);
        if (accessError is not null)
            return accessError;

        var request = await _commandRepository.GetRequestByIdAsync(requestId);
        if (request is null)
        {
            return ServiceResult<BulkCommandRequestStatusDto>.Failure(
                "Bulk command request not found.",
                ServiceErrorType.NotFound);
        }

        if (!CanAccessRequest(request, actorUserId!.Value, actorRole, actorZoneId))
        {
            return ServiceResult<BulkCommandRequestStatusDto>.Failure(
                "ZoneAdmins can only view bulk command requests for their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        return ServiceResult<BulkCommandRequestStatusDto>.Success(MapRequestStatusDto(request));
    }

    public async Task<ServiceResult<List<MeterCommandStatusDto>>> GetRequestCommandsAsync(
        Guid requestId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var accessError = ValidateAdminAccess<List<MeterCommandStatusDto>>(actorUserId, actorRole, actorZoneId);
        if (accessError is not null)
            return accessError;

        var request = await _commandRepository.GetRequestByIdAsync(requestId);
        if (request is null)
        {
            return ServiceResult<List<MeterCommandStatusDto>>.Failure(
                "Bulk command request not found.",
                ServiceErrorType.NotFound);
        }

        if (!CanAccessRequest(request, actorUserId!.Value, actorRole, actorZoneId))
        {
            return ServiceResult<List<MeterCommandStatusDto>>.Failure(
                "ZoneAdmins can only view commands for their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        var commands = await _commandRepository.GetCommandsByRequestIdAsync(requestId);

        return ServiceResult<List<MeterCommandStatusDto>>.Success(
            commands.Select(c => new MeterCommandStatusDto
            {
                CommandId = c.Id,
                BulkCommandRequestId = c.BulkCommandRequestId,
                MeterId = c.MeterId,
                MeterNumber = c.Meter?.MeterNumber ?? string.Empty,
                ZoneId = c.Meter?.ZoneId ?? Guid.Empty,
                CommandType = c.CommandType,
                Status = c.Status,
                Result = c.Result,
                RetryCount = c.RetryCount,
                ExecutedAt = c.ExecutedAt,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            }).ToList());
    }

    private static ServiceResult<T>? ValidateAdminAccess<T>(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole != UserRole.EnterpriseAdmin && actorRole != UserRole.ZoneAdmin)
        {
            return ServiceResult<T>.Failure(
                "Only EnterpriseAdmin and ZoneAdmin users can manage bulk meter commands.",
                ServiceErrorType.Forbidden);
        }

        if (actorUserId is not Guid userId || userId == Guid.Empty)
        {
            return ServiceResult<T>.Failure(
                "Authenticated user ID is required.",
                ServiceErrorType.Forbidden);
        }

        if (actorRole == UserRole.ZoneAdmin && (actorZoneId is not Guid zoneId || zoneId == Guid.Empty))
        {
            return ServiceResult<T>.Failure(
                "ZoneAdmin must be assigned to a valid zone.",
                ServiceErrorType.Forbidden);
        }

        return null;
    }

    private static bool CanAccessRequest(
        BulkCommandRequest request,
        Guid actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.EnterpriseAdmin)
            return true;

        if (actorZoneId is not Guid zoneId)
            return false;

        if (request.Commands.Count == 0)
            return request.RequestedBy == actorUserId;

        return request.Commands.All(c => c.Meter?.ZoneId == zoneId);
    }

    private static BulkCommandRequestStatusDto MapRequestStatusDto(BulkCommandRequest request)
    {
        var pendingCount = request.Commands.Count(c => c.Status == MeterCommandStatus.Pending);
        var queuedCount = request.Commands.Count(c => c.Status == MeterCommandStatus.Queued);
        var processingCount = request.Commands.Count(c => c.Status == MeterCommandStatus.Processing);
        var succeededCount = request.Commands.Count > 0
            ? request.Commands.Count(c => c.Status == MeterCommandStatus.Succeeded)
            : request.SucceededCount;
        var failedCount = request.Commands.Count > 0
            ? request.Commands.Count(c => c.Status == MeterCommandStatus.Failed)
            : request.FailedCount;

        return new BulkCommandRequestStatusDto
        {
            RequestId = request.Id,
            CommandType = request.CommandType,
            RequestedBy = request.RequestedBy,
            RequestedByName = request.Requester?.FullName,
            TotalMeters = request.TotalMeters,
            PendingCount = pendingCount,
            QueuedCount = queuedCount,
            ProcessingCount = processingCount,
            SucceededCount = succeededCount,
            FailedCount = failedCount,
            OverallStatus = ComputeOverallStatus(
                request.TotalMeters,
                pendingCount,
                queuedCount,
                processingCount,
                succeededCount,
                failedCount),
            CreatedAt = request.CreatedAt,
            UpdatedAt = request.UpdatedAt
        };
    }

    private static string ComputeOverallStatus(
        int totalMeters,
        int pendingCount,
        int queuedCount,
        int processingCount,
        int succeededCount,
        int failedCount)
    {
        if (totalMeters <= 0)
            return "Pending";

        if (processingCount > 0)
            return "Processing";

        if (pendingCount == totalMeters)
            return "Pending";

        if (queuedCount == totalMeters)
            return "Queued";

        if (pendingCount > 0 || queuedCount > 0)
            return "InProgress";

        if (succeededCount == totalMeters)
            return "Completed";

        if (failedCount == totalMeters)
            return "Failed";

        return "PartiallyCompleted";
    }
}
