using MDMS.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace MDMS.Infrastructure.Notifications;

public class SimulatedSmsService : ISmsService
{
    private readonly ILogger<SimulatedSmsService> _logger;

    public SimulatedSmsService(ILogger<SimulatedSmsService> logger)
    {
        _logger = logger;
    }

    public Task SendSmsAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Simulated SMS to {PhoneNumber}: {Message}",
            phoneNumber,
            message);

        return Task.CompletedTask;
    }
}
