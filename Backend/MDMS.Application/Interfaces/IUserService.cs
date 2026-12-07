using MDMS.Application.Common;
using MDMS.Application.DTOs.Users;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IUserService
{
    Task<UserDto?> GetByIdAsync(Guid id);

    Task<IEnumerable<UserDto>> GetAllAsync();

    Task<PagedResult<UserDto>> GetPagedAsync(UserQueryRequest query);

    Task<IEnumerable<UserDto>> GetByZoneIdAsync(Guid zoneId);

    Task<IEnumerable<UserDto>> GetCustomersAsync();

    Task<IEnumerable<UserDto>> GetCustomersByZoneIdAsync(Guid zoneId);

    Task<ServiceResult<UserDto>> CreateAsync(
        CreateUserRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<UserDto>> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);

    Task<ServiceResult<UserDto>> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request);

    Task<ServiceResult<UserDto>> SetStatusAsync(
        Guid id,
        UserStatus status,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}