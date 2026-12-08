using MDMS.API.Controllers;
using MDMS.Application.Common;
using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace MDMS.Tests;

public class BulkMeterCommandTests
{
    private sealed class FakeBulkMeterCommandRepository : IBulkMeterCommandRepository
    {
        public List<Meter> Meters { get; } = new();
        public List<BulkCommandRequest> Requests { get; } = new();
        public List<MeterReading> Readings { get; } = new();

        public Task AddRequestAsync(BulkCommandRequest request)
        {
            foreach (var cmd in request.Commands)
            {
                cmd.BulkCommandRequestId = request.Id;
                cmd.BulkCommandRequest = request;
                cmd.Meter = Meters.First(m => m.Id == cmd.MeterId);
            }

            Requests.Add(request);
            return Task.CompletedTask;
        }

        public Task<List<Meter>> GetMetersByIdsAsync(IReadOnlyCollection<Guid> meterIds)
        {
            return Task.FromResult(Meters.Where(m => meterIds.Contains(m.Id)).ToList());
        }

        public Task<BulkCommandRequest?> GetRequestByIdAsync(Guid requestId)
        {
            return Task.FromResult(Requests.FirstOrDefault(r => r.Id == requestId));
        }

        public Task<List<BulkCommandRequest>> GetRequestsAsync(Guid? zoneId = null)
        {
            var query = Requests.AsEnumerable();
            if (zoneId.HasValue)
            {
                query = query.Where(r => r.Commands.Any(c => c.Meter.ZoneId == zoneId.Value));
            }

            return Task.FromResult(query.OrderByDescending(r => r.CreatedAt).ToList());
        }

        public Task<List<MeterCommand>> GetCommandsByRequestIdAsync(Guid requestId)
        {
            var req = Requests.FirstOrDefault(r => r.Id == requestId);
            return Task.FromResult(req?.Commands.OrderBy(c => c.Meter.MeterNumber).ToList() ?? new List<MeterCommand>());
        }

        public Task MarkCommandsQueuedAsync(IReadOnlyCollection<Guid> commandIds, CancellationToken cancellationToken = default)
        {
            foreach (var cmd in Requests.SelectMany(r => r.Commands))
            {
                if (commandIds.Contains(cmd.Id) && cmd.Status == MeterCommandStatus.Pending)
                {
                    cmd.Status = MeterCommandStatus.Queued;
                    cmd.UpdatedAt = DateTime.UtcNow;
                }
            }

            return Task.CompletedTask;
        }

        public Task<MeterCommand?> GetCommandForExecutionAsync(Guid commandId, CancellationToken cancellationToken = default)
        {
            var cmd = Requests.SelectMany(r => r.Commands).FirstOrDefault(c => c.Id == commandId);
            return Task.FromResult(cmd);
        }

        public Task<decimal?> GetLatestReadingValueAsync(Guid meterId, CancellationToken cancellationToken = default)
        {
            var latest = Readings
                .Where(r => r.MeterId == meterId)
                .OrderByDescending(r => r.ReadingTimeStamp)
                .Select(r => (decimal?)r.ReadingValue)
                .FirstOrDefault();
            return Task.FromResult(latest);
        }

        public Task AddMeterReadingAsync(MeterReading reading, CancellationToken cancellationToken = default)
        {
            Readings.Add(reading);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeMeterCommandPublisher : IMeterCommandPublisher
    {
        public List<MeterCommandMessage> PublishedMessages { get; } = new();
        public bool ShouldThrow { get; set; }
        public Func<bool>? VerifyBeforePublish { get; set; }

        public Task<IReadOnlyList<Guid>> PublishCommandsAsync(
            IReadOnlyCollection<MeterCommandMessage> messages,
            CancellationToken cancellationToken = default)
        {
            if (VerifyBeforePublish is not null)
                Assert.True(VerifyBeforePublish());

            if (ShouldThrow)
                throw new InvalidOperationException("Simulated RabbitMQ connection failure.");

            PublishedMessages.AddRange(messages);
            return Task.FromResult<IReadOnlyList<Guid>>(messages.Select(m => m.CommandId).ToList());
        }
    }

    private static (BulkMeterCommandService Service, FakeBulkMeterCommandRepository Repo, FakeMeterCommandPublisher Publisher, FakeAuditLogService Audit) CreateSut()
    {
        var repo = new FakeBulkMeterCommandRepository();
        var publisher = new FakeMeterCommandPublisher();
        var audit = new FakeAuditLogService();
        var service = new BulkMeterCommandService(repo, publisher, audit, NullLogger<BulkMeterCommandService>.Instance);
        return (service, repo, publisher, audit);
    }

    [Fact]
    public async Task CreateBulkCommand_EnterpriseAdmin_PersistsPendingThenPublishesAndMarksQueued()
    {
        var (service, repo, publisher, audit) = CreateSut();
        var zone1Id = Guid.NewGuid();
        var zone2Id = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        var meter1 = new Meter { MeterNumber = "MTR-001", ZoneId = zone1Id, CustomerId = Guid.NewGuid() };
        var meter2 = new Meter { MeterNumber = "MTR-002", ZoneId = zone2Id, CustomerId = Guid.NewGuid() };
        repo.Meters.AddRange([meter1, meter2]);

        // Verify records were already persisted as Pending before publishing runs.
        publisher.VerifyBeforePublish = () =>
            repo.Requests.Count == 1 &&
            repo.Requests[0].Commands.All(c => c.Status == MeterCommandStatus.Pending);

        var result = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto
            {
                CommandType = MeterCommandType.PingMeter,
                MeterIds = [meter1.Id, meter2.Id]
            },
            adminId,
            UserRole.EnterpriseAdmin,
            null);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data!.TotalMeters);
        Assert.Equal(0, result.Data.PendingCount);
        Assert.Equal(2, result.Data.QueuedCount);
        Assert.Equal(MeterCommandType.PingMeter, result.Data.CommandType);

        var saved = Assert.Single(repo.Requests);
        Assert.Equal(adminId, saved.RequestedBy);
        Assert.Equal(2, saved.Commands.Count);
        Assert.All(saved.Commands, cmd => Assert.Equal(MeterCommandStatus.Queued, cmd.Status));
        Assert.Equal(2, publisher.PublishedMessages.Count);
        Assert.Contains(audit.Logs, l => l.Action == "Create" && l.Resource == "BulkCommandRequest");
    }

    [Fact]
    public async Task CreateBulkCommand_WhenPublisherFails_PreservesPendingRecordsWithoutCrashing()
    {
        var (service, repo, publisher, _) = CreateSut();
        var zoneId = Guid.NewGuid();
        var meter = new Meter { MeterNumber = "MTR-FAIL", ZoneId = zoneId, CustomerId = Guid.NewGuid() };
        repo.Meters.Add(meter);
        publisher.ShouldThrow = true;

        var result = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto
            {
                CommandType = MeterCommandType.RequestLatestReading,
                MeterIds = [meter.Id]
            },
            Guid.NewGuid(),
            UserRole.EnterpriseAdmin,
            null);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Data!.PendingCount);
        Assert.Equal(0, result.Data.QueuedCount);
        Assert.Contains("RabbitMQ publishing failed", result.Data.Message);

        var saved = Assert.Single(repo.Requests);
        Assert.All(saved.Commands, cmd => Assert.Equal(MeterCommandStatus.Pending, cmd.Status));
    }

    [Fact]
    public async Task CreateBulkCommand_RejectsEmptyDuplicatesInvalidCommandAndMissingMeters()
    {
        var (service, repo, _, _) = CreateSut();
        var meter = new Meter { MeterNumber = "MTR-100", ZoneId = Guid.NewGuid(), CustomerId = Guid.NewGuid() };
        repo.Meters.Add(meter);
        var adminId = Guid.NewGuid();

        var emptyResult = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto { CommandType = MeterCommandType.PingMeter, MeterIds = [] },
            adminId,
            UserRole.EnterpriseAdmin,
            null);
        Assert.False(emptyResult.Succeeded);
        Assert.Equal(ServiceErrorType.Validation, emptyResult.ErrorType);

        var duplicateResult = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto { CommandType = MeterCommandType.PingMeter, MeterIds = [meter.Id, meter.Id] },
            adminId,
            UserRole.EnterpriseAdmin,
            null);
        Assert.False(duplicateResult.Succeeded);
        Assert.Equal(ServiceErrorType.Validation, duplicateResult.ErrorType);

        var invalidCommandResult = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto { CommandType = (MeterCommandType)999, MeterIds = [meter.Id] },
            adminId,
            UserRole.EnterpriseAdmin,
            null);
        Assert.False(invalidCommandResult.Succeeded);
        Assert.Equal(ServiceErrorType.Validation, invalidCommandResult.ErrorType);

        var missingMeterResult = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto { CommandType = MeterCommandType.RequestLatestReading, MeterIds = [meter.Id, Guid.NewGuid()] },
            adminId,
            UserRole.EnterpriseAdmin,
            null);
        Assert.False(missingMeterResult.Succeeded);
        Assert.Equal(ServiceErrorType.NotFound, missingMeterResult.ErrorType);
    }

    [Fact]
    public async Task CreateAndQuery_EnforcesRoleAndZoneIsolation()
    {
        var (service, repo, _, _) = CreateSut();
        var zone1Id = Guid.NewGuid();
        var zone2Id = Guid.NewGuid();
        var zone1AdminId = Guid.NewGuid();
        var zone2AdminId = Guid.NewGuid();

        var meterZone1 = new Meter { MeterNumber = "MTR-Z1", ZoneId = zone1Id, CustomerId = Guid.NewGuid() };
        var meterZone2 = new Meter { MeterNumber = "MTR-Z2", ZoneId = zone2Id, CustomerId = Guid.NewGuid() };
        repo.Meters.AddRange([meterZone1, meterZone2]);

        // Customer cannot issue commands.
        var customerAttempt = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto { CommandType = MeterCommandType.PingMeter, MeterIds = [meterZone1.Id] },
            Guid.NewGuid(),
            UserRole.Customer,
            zone1Id);
        Assert.False(customerAttempt.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, customerAttempt.ErrorType);

        // ZoneAdmin 1 cannot target Zone 2 meter.
        var crossZoneAttempt = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto { CommandType = MeterCommandType.PingMeter, MeterIds = [meterZone1.Id, meterZone2.Id] },
            zone1AdminId,
            UserRole.ZoneAdmin,
            zone1Id);
        Assert.False(crossZoneAttempt.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, crossZoneAttempt.ErrorType);

        // ZoneAdmin 1 can target Zone 1 meter.
        var zone1Create = await service.CreateBulkCommandAsync(
            new BulkMeterCommandRequestDto { CommandType = MeterCommandType.RequestLatestReading, MeterIds = [meterZone1.Id] },
            zone1AdminId,
            UserRole.ZoneAdmin,
            zone1Id);
        Assert.True(zone1Create.Succeeded);
        var requestId = zone1Create.Data!.RequestId;

        // ZoneAdmin 2 cannot view Zone 1 request or commands.
        var zone2Status = await service.GetRequestStatusAsync(requestId, zone2AdminId, UserRole.ZoneAdmin, zone2Id);
        Assert.False(zone2Status.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, zone2Status.ErrorType);

        var zone2Commands = await service.GetRequestCommandsAsync(requestId, zone2AdminId, UserRole.ZoneAdmin, zone2Id);
        Assert.False(zone2Commands.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, zone2Commands.ErrorType);

        // ZoneAdmin 1 and EnterpriseAdmin can view request status and commands.
        var zone1Status = await service.GetRequestStatusAsync(requestId, zone1AdminId, UserRole.ZoneAdmin, zone1Id);
        Assert.True(zone1Status.Succeeded);
        Assert.Equal(1, zone1Status.Data!.QueuedCount);
        Assert.Equal("Queued", zone1Status.Data.OverallStatus);

        var commands = await service.GetRequestCommandsAsync(requestId, Guid.NewGuid(), UserRole.EnterpriseAdmin, null);
        Assert.True(commands.Succeeded);
        var cmd = Assert.Single(commands.Data!);
        Assert.Equal("MTR-Z1", cmd.MeterNumber);
        Assert.Equal(MeterCommandStatus.Queued, cmd.Status);
    }

    [Fact]
    public async Task MeterCommandsController_CreateAndGetEndpoints_ReturnExpectedHttpResults()
    {
        var (service, repo, _, _) = CreateSut();
        var zoneId = Guid.NewGuid();
        var meter = new Meter { MeterNumber = "MTR-API-1", ZoneId = zoneId, CustomerId = Guid.NewGuid() };
        repo.Meters.Add(meter);

        var controller = new MeterCommandsController(
            service,
            new FakeCurrentUserService
            {
                UserId = Guid.NewGuid(),
                Role = UserRole.ZoneAdmin,
                ZoneId = zoneId
            });

        var createAction = await controller.CreateBulkCommand(new BulkMeterCommandRequestDto
        {
            CommandType = MeterCommandType.PingMeter,
            MeterIds = [meter.Id]
        });

        var created = Assert.IsType<CreatedAtActionResult>(createAction);
        var responseDto = Assert.IsType<BulkMeterCommandResponseDto>(created.Value);

        var statusAction = await controller.GetRequestStatus(responseDto.RequestId);
        var statusOk = Assert.IsType<OkObjectResult>(statusAction);
        var statusDto = Assert.IsType<BulkCommandRequestStatusDto>(statusOk.Value);
        Assert.Equal(responseDto.RequestId, statusDto.RequestId);

        var commandsAction = await controller.GetRequestCommands(responseDto.RequestId);
        var commandsOk = Assert.IsType<OkObjectResult>(commandsAction);
        var commandList = Assert.IsType<List<MeterCommandStatusDto>>(commandsOk.Value);
        Assert.Single(commandList);

        // Cross-zone access via controller returns 403 Forbidden.
        var otherZoneController = new MeterCommandsController(
            service,
            new FakeCurrentUserService
            {
                UserId = Guid.NewGuid(),
                Role = UserRole.ZoneAdmin,
                ZoneId = Guid.NewGuid()
            });

        var forbiddenResult = await otherZoneController.GetRequestStatus(responseDto.RequestId);
        var objResult = Assert.IsType<ObjectResult>(forbiddenResult);
        Assert.Equal(StatusCodes.Status403Forbidden, objResult.StatusCode);
    }
}
