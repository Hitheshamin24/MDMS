using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IZoneRepository
{
    Task<Zone?> GetByIdAsync(Guid id);

    Task<IEnumerable<Zone>> GetAllAsync();

    Task<Zone?> GetByAdminIdAsync(Guid adminId);

    Task<bool> ExistsByNameAsync(string name, Guid? excludeZoneId = null);

    Task<bool> HasActiveMetersAsync(Guid zoneId);

    Task AddAsync(Zone zone);

    Task UpdateAsync(Zone zone);
}