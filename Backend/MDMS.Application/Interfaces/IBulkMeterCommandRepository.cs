using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IBulkMeterCommandRepository
{
    Task AddRequestAsync(BulkCommandRequest request);

    Task<List<Meter>> GetMetersByIdsAsync(IReadOnlyCollection<Guid> meterIds);

    Task<BulkCommandRequest?> GetRequestByIdAsync(Guid requestId);

    Task<List<BulkCommandRequest>> GetRequestsAsync(Guid? zoneId = null);

    Task<List<MeterCommand>> GetCommandsByRequestIdAsync(Guid requestId);
}
