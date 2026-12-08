using MDMS.Application.DTOs.MeterCommands;

namespace MDMS.Application.Interfaces;

public enum CommandProcessOutcome
{
    Succeeded = 1,
    AlreadyCompleted = 2,
    NotFound = 3,
    RetryableFailure = 4,
    PermanentlyFailed = 5
}

public interface IMeterCommandProcessor
{
    Task<CommandProcessOutcome> ProcessAsync(
        MeterCommandMessage message,
        int maxRetries,
        CancellationToken cancellationToken = default);
}
