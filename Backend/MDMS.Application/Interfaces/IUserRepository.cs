using MDMS.Application.Common;
using MDMS.Application.DTOs.Users;
using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);

    Task<IEnumerable<User>> GetAllAsync();

    Task<PagedResult<User>> GetPagedAsync(UserQueryRequest query);

    Task<IEnumerable<User>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<User>> GetCustomersAsync();

    Task<IEnumerable<User>> GetCustomersByZoneIdAsync(Guid zoneId);

    Task<bool> ExistsByEmailAsync(string email, Guid? excludeUserId = null);

    Task AddAsync(User user);

    Task UpdateAsync(User user);

    Task DeleteAsync(User user);
}