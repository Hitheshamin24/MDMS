using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IBillRepository
{
    Task<Bill?> GetByIdAsync(Guid id);

    Task<IEnumerable<Bill>> GetAllAsync();

    Task<IEnumerable<Bill>> GetByCustomerIdAsync(Guid customerId);

    Task<IEnumerable<Bill>> GetByMeterIdAsync(Guid meterId);

    Task<IEnumerable<Bill>> GetByStatusAsync(BillStatus status);
}