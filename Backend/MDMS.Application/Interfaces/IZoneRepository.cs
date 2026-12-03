using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IZoneRepository
{
    Task<Zone?> GetByIdAsync(Guid id);

    Task<IEnumerable<Zone>> GetAllAsync();

    Task<Zone?> GetByAdminIdAsync(Guid adminId);
}