using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);

    Task<IEnumerable<User>> GetAllAsync();

    Task<IEnumerable<User>> GetByZoneIdAsync(Guid zoneId);
}