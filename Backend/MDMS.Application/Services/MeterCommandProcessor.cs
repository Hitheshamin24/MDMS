using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MDMS.Application.Services;

public class MeterCommandProcessor : IMeterCommandProcessor
{
    private readonly IBulkMeterCommandRepository _commandRepository;
    private readonly IMeterCommandSimulator _simulator;
    private readonly IAlertService _alertService;
    private readonly ILogger<MeterCommandProcessor> _logger;

    public MeterCommandProcessor(
        IBulkMeterCommandRepository commandRepository,
        IMeterCommandSimulator simulator,
        IAlertService alertService,
        ILogger<MeterCommandProcessor> logger)
    {
        _commandRepository = commandRepository;
        _simulator = simulator;
        _alertService = alertService;
        _logger = logger;
    }

    public async Task<CommandProcessOutcome> ProcessAsync(
        MeterCommandMessage message,
        int maxRetries,
        CancellationToken cancellationToken = default)
    {
        var effectiveMaxRetries = Math.Max(1, maxRetries);

        var command = await _commandRepository.GetCommandForExecutionAsync(message.CommandId, cancellationToken);
        if (command is null)
        {
            _logger.LogWarning(
                "Meter command {CommandId} was not found in database. Skipping message.",
                message.CommandId);
            return CommandProcessOutcome.NotFound;
        }

        // Idempotency guard: never re-execute a command that already reached a terminal status.
        if (command.Status == MeterCommandStatus.Succeeded || command.Status == MeterCommandStatus.Failed)
        {
            _logger.LogInformation(
                "Skipping already completed meter command {CommandId} with status {Status}.",
                command.Id,
                command.Status);
            return CommandProcessOutcome.AlreadyCompleted;
        }

        if (command.RetryCount >= effectiveMaxRetries)
        {
            MarkCommandFailed(command, $"Maximum retry limit ({effectiveMaxRetries}) already reached.");
            await _commandRepository.SaveChangesAsync(cancellationToken);
            return CommandProcessOutcome.PermanentlyFailed;
        }

        var now = DateTime.UtcNow;
        command.Status = MeterCommandStatus.Processing;
        command.UpdatedAt = now;
        await _commandRepository.SaveChangesAsync(cancellationToken);

        try
        {
            if (command.Meter is null)
                throw new InvalidOperationException($"Meter {command.MeterId} was not found.");

            if (command.Meter.Status != MeterStatus.Active)
                throw new InvalidOperationException($"Meter {command.Meter.MeterNumber} is inactive ({command.Meter.Status}).");

            string resultText;
            decimal? recordedConsumptionDelta = null;
            switch (command.CommandType)
            {
                case MeterCommandType.PingMeter:
                    resultText = await _simulator.SimulatePingAsync(command.Meter, cancellationToken);
                    break;

                case MeterCommandType.RequestLatestReading:
                    var latestValue = await _commandRepository.GetLatestReadingValueAsync(command.MeterId, cancellationToken);
                    var nextReadingValue = await _simulator.SimulateNextReadingAsync(command.Meter, latestValue, cancellationToken);

                    await _commandRepository.AddMeterReadingAsync(new MeterReading
                    {
                        MeterId = command.MeterId,
                        ReadingValue = nextReadingValue,
                        ReadingTimeStamp = DateTime.UtcNow,
                        Source = ReadingSource.Automated,
                        Notes = $"Collected via bulk command {command.Id}"
                    }, cancellationToken);

                    if (latestValue.HasValue && nextReadingValue > latestValue.Value)
                        recordedConsumptionDelta = nextReadingValue - latestValue.Value;

                    resultText = $"Latest reading recorded: {nextReadingValue:F2} kWh.";
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported command type: {command.CommandType}.");
            }

            var completedAt = DateTime.UtcNow;
            command.Status = MeterCommandStatus.Succeeded;
            command.Result = resultText;
            command.ExecutedAt = completedAt;
            command.UpdatedAt = completedAt;

            UpdateParentSummaryCounts(command.BulkCommandRequest, completedAt);
            await _commandRepository.SaveChangesAsync(cancellationToken);

            if (recordedConsumptionDelta.HasValue)
            {
                var periodStartUtc = new DateTime(completedAt.Year, completedAt.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                await _alertService.EvaluateHighConsumptionAsync(
                    command.Meter,
                    recordedConsumptionDelta.Value,
                    periodStartUtc,
                    periodStartUtc.AddMonths(1));
            }

            _logger.LogInformation(
                "Meter command {CommandId} ({CommandType}) for meter {MeterNumber} succeeded: {Result}",
                command.Id,
                command.CommandType,
                command.Meter.MeterNumber,
                resultText);

            return CommandProcessOutcome.Succeeded;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Restore Queued status if shutting down gracefully mid-execution so another run can pick it up.
            command.Status = MeterCommandStatus.Queued;
            command.UpdatedAt = DateTime.UtcNow;
            await _commandRepository.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            command.RetryCount += 1;
            var failedAt = DateTime.UtcNow;
            command.UpdatedAt = failedAt;

            if (command.RetryCount >= effectiveMaxRetries)
            {
                MarkCommandFailed(command, $"Failed after {command.RetryCount} attempt(s): {ex.Message}");
                await _commandRepository.SaveChangesAsync(cancellationToken);

                _logger.LogError(
                    ex,
                    "Meter command {CommandId} for meter {MeterId} permanently failed after {RetryCount} attempt(s).",
                    command.Id,
                    command.MeterId,
                    command.RetryCount);

                return CommandProcessOutcome.PermanentlyFailed;
            }

            command.Status = MeterCommandStatus.Queued;
            command.Result = $"Attempt {command.RetryCount} failed: {ex.Message}";
            await _commandRepository.SaveChangesAsync(cancellationToken);

            _logger.LogWarning(
                ex,
                "Meter command {CommandId} for meter {MeterId} failed on attempt {RetryCount}/{MaxRetries}. Re-queuing.",
                command.Id,
                command.MeterId,
                command.RetryCount,
                effectiveMaxRetries);

            return CommandProcessOutcome.RetryableFailure;
        }
    }

    private static void MarkCommandFailed(MeterCommand command, string message)
    {
        var now = DateTime.UtcNow;
        command.Status = MeterCommandStatus.Failed;
        command.Result = message;
        command.ExecutedAt = now;
        command.UpdatedAt = now;
        UpdateParentSummaryCounts(command.BulkCommandRequest, now);
    }

    private static void UpdateParentSummaryCounts(BulkCommandRequest? bulkRequest, DateTime timestamp)
    {
        if (bulkRequest is null)
            return;

        bulkRequest.SucceededCount = bulkRequest.Commands.Count(c => c.Status == MeterCommandStatus.Succeeded);
        bulkRequest.FailedCount = bulkRequest.Commands.Count(c => c.Status == MeterCommandStatus.Failed);
        bulkRequest.UpdatedAt = timestamp;
    }
}
