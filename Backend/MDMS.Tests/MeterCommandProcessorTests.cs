using MDMS.Application.Common;
using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MDMS.Tests;

public class MeterCommandProcessorTests
{
    private sealed class InMemoryCommandExecutionRepository : IBulkMeterCommandRepository
    {
        public List<Meter> Meters { get; } = new();
        public List<BulkCommandRequest> Requests { get; } = new();
        public List<MeterReading> Readings { get; } = new();

        public Task AddRequestAsync(BulkCommandRequest request)
        {
            Requests.Add(request);
            return Task.CompletedTask;
        }

        public Task<List<Meter>> GetMetersByIdsAsync(IReadOnlyCollection<Guid> meterIds) =>
            Task.FromResult(Meters.Where(m => meterIds.Contains(m.Id)).ToList());

        public Task<BulkCommandRequest?> GetRequestByIdAsync(Guid requestId) =>
            Task.FromResult(Requests.FirstOrDefault(r => r.Id == requestId));

        public Task<List<BulkCommandRequest>> GetRequestsAsync(Guid? zoneId = null) =>
            Task.FromResult(Requests.ToList());

        public Task<List<MeterCommand>> GetCommandsByRequestIdAsync(Guid requestId) =>
            Task.FromResult(Requests.FirstOrDefault(r => r.Id == requestId)?.Commands.ToList() ?? new List<MeterCommand>());

        public Task MarkCommandsQueuedAsync(IReadOnlyCollection<Guid> commandIds, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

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

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeMeterCommandSimulator : IMeterCommandSimulator
    {
        public int FailuresRemaining { get; set; }
        public int PingCallCount { get; private set; }
        public int ReadingCallCount { get; private set; }

        public Task<string> SimulatePingAsync(Meter meter, CancellationToken cancellationToken = default)
        {
            PingCallCount++;
            if (FailuresRemaining > 0)
            {
                FailuresRemaining--;
                throw new TimeoutException("Meter did not respond.");
            }

            return Task.FromResult($"Ping OK for {meter.MeterNumber}");
        }

        public Task<decimal> SimulateNextReadingAsync(Meter meter, decimal? latestReadingValue, CancellationToken cancellationToken = default)
        {
            ReadingCallCount++;
            if (FailuresRemaining > 0)
            {
                FailuresRemaining--;
                throw new TimeoutException("Meter reading timeout.");
            }

            return Task.FromResult((latestReadingValue ?? 1000m) + 3.25m);
        }
    }

    private static (MeterCommandProcessor Processor, InMemoryCommandExecutionRepository Repo, FakeMeterCommandSimulator Simulator, MeterCommand Command, BulkCommandRequest Request)
        CreateScenario(MeterCommandType commandType, MeterStatus meterStatus = MeterStatus.Active)
    {
        var repo = new InMemoryCommandExecutionRepository();
        var simulator = new FakeMeterCommandSimulator();

        var meter = new Meter
        {
            MeterNumber = "MTR-SIM-1",
            ZoneId = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            Status = meterStatus
        };
        repo.Meters.Add(meter);

        var request = new BulkCommandRequest
        {
            CommandType = commandType,
            RequestedBy = Guid.NewGuid(),
            TotalMeters = 1
        };

        var command = new MeterCommand
        {
            BulkCommandRequestId = request.Id,
            BulkCommandRequest = request,
            MeterId = meter.Id,
            Meter = meter,
            CommandType = commandType,
            Status = MeterCommandStatus.Queued
        };
        request.Commands.Add(command);
        repo.Requests.Add(request);

        var alertService = new AlertService(
            new FakeAlertRepository(),
            new FakeZoneSettingsRepository(),
            new FakeMeterRepository(),
            Options.Create(new AlertSettings { DefaultHighConsumptionThreshold = 300m }),
            new FakeAuditLogService(),
            NullLogger<AlertService>.Instance);

        var processor = new MeterCommandProcessor(repo, simulator, alertService, NullLogger<MeterCommandProcessor>.Instance);
        return (processor, repo, simulator, command, request);
    }

    [Fact]
    public async Task ProcessAsync_PingMeter_SucceedsAndUpdatesParentCounts()
    {
        var (processor, _, simulator, command, request) = CreateScenario(MeterCommandType.PingMeter);
        var msg = new MeterCommandMessage { CommandId = command.Id, MeterId = command.MeterId, CommandType = MeterCommandType.PingMeter };

        var outcome = await processor.ProcessAsync(msg, maxRetries: 3);

        Assert.Equal(CommandProcessOutcome.Succeeded, outcome);
        Assert.Equal(MeterCommandStatus.Succeeded, command.Status);
        Assert.Equal("Ping OK for MTR-SIM-1", command.Result);
        Assert.NotNull(command.ExecutedAt);
        Assert.Equal(1, request.SucceededCount);
        Assert.Equal(0, request.FailedCount);
        Assert.Equal(1, simulator.PingCallCount);
    }

    [Fact]
    public async Task ProcessAsync_RequestLatestReading_RecordsAutomatedMeterReading()
    {
        var (processor, repo, _, command, request) = CreateScenario(MeterCommandType.RequestLatestReading);
        repo.Readings.Add(new MeterReading
        {
            MeterId = command.MeterId,
            ReadingValue = 1250.50m,
            ReadingTimeStamp = DateTime.UtcNow.AddDays(-1),
            Source = ReadingSource.Automated
        });

        var msg = new MeterCommandMessage { CommandId = command.Id, MeterId = command.MeterId, CommandType = MeterCommandType.RequestLatestReading };
        var outcome = await processor.ProcessAsync(msg, maxRetries: 3);

        Assert.Equal(CommandProcessOutcome.Succeeded, outcome);
        Assert.Equal(MeterCommandStatus.Succeeded, command.Status);
        Assert.Equal(1, request.SucceededCount);
        Assert.Equal(2, repo.Readings.Count);
        var addedReading = repo.Readings.Last();
        Assert.Equal(1253.75m, addedReading.ReadingValue);
        Assert.Equal(ReadingSource.Automated, addedReading.Source);
    }

    [Fact]
    public async Task ProcessAsync_DuplicateDelivery_IsIdempotent()
    {
        var (processor, _, simulator, command, request) = CreateScenario(MeterCommandType.PingMeter);
        var msg = new MeterCommandMessage { CommandId = command.Id, MeterId = command.MeterId, CommandType = MeterCommandType.PingMeter };

        var first = await processor.ProcessAsync(msg, maxRetries: 3);
        var second = await processor.ProcessAsync(msg, maxRetries: 3);

        Assert.Equal(CommandProcessOutcome.Succeeded, first);
        Assert.Equal(CommandProcessOutcome.AlreadyCompleted, second);
        Assert.Equal(1, simulator.PingCallCount);
        Assert.Equal(1, request.SucceededCount);
    }

    [Fact]
    public async Task ProcessAsync_BoundedRetries_RecoversOrMarksFailedAtLimit()
    {
        // Case 1: Transient failure recovers on 2nd attempt.
        var (processor1, _, simulator1, command1, request1) = CreateScenario(MeterCommandType.PingMeter);
        simulator1.FailuresRemaining = 1;
        var msg1 = new MeterCommandMessage { CommandId = command1.Id, MeterId = command1.MeterId, CommandType = MeterCommandType.PingMeter };

        Assert.Equal(CommandProcessOutcome.RetryableFailure, await processor1.ProcessAsync(msg1, maxRetries: 3));
        Assert.Equal(1, command1.RetryCount);
        Assert.Equal(MeterCommandStatus.Queued, command1.Status);

        Assert.Equal(CommandProcessOutcome.Succeeded, await processor1.ProcessAsync(msg1, maxRetries: 3));
        Assert.Equal(MeterCommandStatus.Succeeded, command1.Status);
        Assert.Equal(1, request1.SucceededCount);

        // Case 2: Inactive meter exhausts MaxRetries=2 and becomes Failed.
        var (processor2, _, _, command2, request2) = CreateScenario(MeterCommandType.PingMeter, MeterStatus.Inactive);
        var msg2 = new MeterCommandMessage { CommandId = command2.Id, MeterId = command2.MeterId, CommandType = MeterCommandType.PingMeter };

        Assert.Equal(CommandProcessOutcome.RetryableFailure, await processor2.ProcessAsync(msg2, maxRetries: 2));
        Assert.Equal(1, command2.RetryCount);
        Assert.Equal(CommandProcessOutcome.PermanentlyFailed, await processor2.ProcessAsync(msg2, maxRetries: 2));
        Assert.Equal(2, command2.RetryCount);
        Assert.Equal(MeterCommandStatus.Failed, command2.Status);
        Assert.Equal(1, request2.FailedCount);
        Assert.Equal(0, request2.SucceededCount);
    }
}
