using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IMeterRepository
{
    Task<Meter?> GetByIdAsync(Guid id);

    Task<IEnumerable<Meter>> GetAllAsync();

    Task<IEnumerable<Meter>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<Meter>> GetByZoneIdAsync(Guid zoneId);

    Task<bool> ExistsByMeterNumberAsync(string meterNumber, Guid? excludeMeterId = null);

    Task AddAsync(Meter meter);

    Task UpdateAsync(Meter meter);
}