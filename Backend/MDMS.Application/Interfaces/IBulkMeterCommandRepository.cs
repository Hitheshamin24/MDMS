using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IBulkMeterCommandRepository
{
    Task AddRequestAsync(BulkCommandRequest request);

    Task<List<Meter>> GetMetersByIdsAsync(IReadOnlyCollection<Guid> meterIds);

    Task<BulkCommandRequest?> GetRequestByIdAsync(Guid requestId);

    Task<List<BulkCommandRequest>> GetRequestsAsync(Guid? zoneId = null);

    Task<List<MeterCommand>> GetCommandsByRequestIdAsync(Guid requestId);

    Task MarkCommandsQueuedAsync(IReadOnlyCollection<Guid> commandIds, CancellationToken cancellationToken = default);

    Task<MeterCommand?> GetCommandForExecutionAsync(Guid commandId, CancellationToken cancellationToken = default);

    Task<decimal?> GetLatestReadingValueAsync(Guid meterId, CancellationToken cancellationToken = default);

    Task AddMeterReadingAsync(MeterReading reading, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
