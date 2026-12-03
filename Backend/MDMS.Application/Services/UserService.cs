using MDMS.Application.DTOs.Users;
using MDMS.Application.Interfaces;

namespace MDMS.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserDto?> GetByIdAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);

        if (user is null)
            return null;

        return MapToDto(user);
    }

    public async Task<IEnumerable<UserDto>> GetAllAsync()
    {
        var users = await _userRepository.GetAllAsync();

        return users.Select(MapToDto);
    }

    public async Task<IEnumerable<UserDto>> GetByZoneIdAsync(Guid zoneId)
    {
        var users = await _userRepository.GetByZoneIdAsync(zoneId);

        return users.Select(MapToDto);
    }

    private static UserDto MapToDto(MDMS.Domain.Entities.User user)
    {
        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            Role = user.Role,
            ZoneId = user.ZoneId,
            ZoneName = user.Zone?.Name,
            Status = user.Status
        };
    }
}