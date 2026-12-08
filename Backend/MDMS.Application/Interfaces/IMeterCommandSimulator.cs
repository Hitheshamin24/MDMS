using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IMeterCommandSimulator
{
    Task<string> SimulatePingAsync(Meter meter, CancellationToken cancellationToken = default);

    Task<decimal> SimulateNextReadingAsync(Meter meter, decimal? latestReadingValue, CancellationToken cancellationToken = default);
}
