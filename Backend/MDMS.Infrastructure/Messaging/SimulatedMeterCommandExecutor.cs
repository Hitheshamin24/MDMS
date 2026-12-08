using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;

namespace MDMS.Infrastructure.Messaging;

public class SimulatedMeterCommandExecutor : IMeterCommandSimulator
{
    public async Task<string> SimulatePingAsync(Meter meter, CancellationToken cancellationToken = default)
    {
        var latencyMs = Random.Shared.Next(45, 160);
        await Task.Delay(latencyMs, cancellationToken);
        return $"Ping succeeded in {latencyMs} ms. Meter {meter.MeterNumber} is online.";
    }

    public async Task<decimal> SimulateNextReadingAsync(
        Meter meter,
        decimal? latestReadingValue,
        CancellationToken cancellationToken = default)
    {
        var latencyMs = Random.Shared.Next(60, 180);
        await Task.Delay(latencyMs, cancellationToken);

        var baseline = latestReadingValue ?? 1000m;
        var increment = Math.Round((decimal)(Random.Shared.NextDouble() * 4.5 + 0.5), 2);
        return Math.Round(baseline + increment, 2);
    }
}
