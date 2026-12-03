using MDMS.Application.DTOs.Users;

namespace MDMS.Application.Interfaces;

public interface IUserService
{
    Task<UserDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<UserDto>> GetAllAsync();

    Task<IEnumerable<UserDto>> GetByZoneIdAsync(Guid zoneId);
}