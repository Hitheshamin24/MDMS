using MDMS.Application.Common;
using MDMS.Application.DTOs.Users;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IAuthService _authService;
    private readonly IAuditLogService _auditLogService;

    public UserService(
        IUserRepository userRepository,
        IZoneRepository zoneRepository,
        IAuthService authService,
        IAuditLogService auditLogService)
    {
        _userRepository = userRepository;
        _zoneRepository = zoneRepository;
        _authService = authService;
        _auditLogService = auditLogService;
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

    public async Task<PagedResult<UserDto>> GetPagedAsync(UserQueryRequest query)
    {
        var paged = await _userRepository.GetPagedAsync(query);

        return PagedResult<UserDto>.Create(
            paged.Items.Select(MapToDto).ToList(),
            paged.TotalCount,
            paged.Page,
            paged.PageSize);
    }

    public async Task<IEnumerable<UserDto>> GetByZoneIdAsync(Guid zoneId)
    {
        var users = await _userRepository.GetByZoneIdAsync(zoneId);

        return users.Select(MapToDto);
    }

    public async Task<IEnumerable<UserDto>> GetCustomersAsync()
    {
        var customers = await _userRepository.GetCustomersAsync();

        return customers.Select(MapToDto);
    }

    public async Task<IEnumerable<UserDto>> GetCustomersByZoneIdAsync(Guid zoneId)
    {
        var customers = await _userRepository.GetCustomersByZoneIdAsync(zoneId);

        return customers.Select(MapToDto);
    }

    public async Task<ServiceResult<UserDto>> CreateAsync(
        CreateUserRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<UserDto>.Failure(
                "Customers are not permitted to create accounts.",
                ServiceErrorType.Forbidden);
        }

        Guid? targetZoneId = request.ZoneId;
        if (actorRole == UserRole.ZoneAdmin)
        {
            if (actorZoneId is not Guid adminZoneId)
            {
                return ServiceResult<UserDto>.Failure(
                    "ZoneAdmin must be assigned to a zone.",
                    ServiceErrorType.Forbidden);
            }

            if (request.Role != UserRole.Customer)
            {
                return ServiceResult<UserDto>.Failure(
                    "ZoneAdmins can only create Customer accounts.",
                    ServiceErrorType.Forbidden);
            }

            if (request.ZoneId.HasValue && request.ZoneId.Value != adminZoneId)
            {
                return ServiceResult<UserDto>.Failure(
                    "ZoneAdmins can only create Customers within their own zone.",
                    ServiceErrorType.Forbidden);
            }

            targetZoneId = adminZoneId;
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(email))
        {
            return ServiceResult<UserDto>.Failure(
                $"A user with email '{email}' already exists.",
                ServiceErrorType.Conflict);
        }

        var (zone, zoneError) = await ValidateZoneForRoleAsync(request.Role, targetZoneId);
        if (zoneError is not null)
            return zoneError;

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            Role = request.Role,
            ZoneId = targetZoneId,
            Status = UserStatus.Active
        };

        await _userRepository.AddAsync(user);

        var provisionResult = await _authService.ProvisionAccountAsync(
            user,
            request.SendPasswordSetupEmail);

        if (!provisionResult.Succeeded)
        {
            await _userRepository.DeleteAsync(user);
            return ServiceResult<UserDto>.Failure(
                provisionResult.ErrorMessage ?? "Failed to provision Identity account.",
                provisionResult.ErrorType);
        }

        user.Zone = zone;
        var resource = user.Role == UserRole.Customer ? "Customer" : "User";
        await _auditLogService.LogAsync(actorUserId, "Create", resource, "Success");

        return ServiceResult<UserDto>.Success(MapToDto(user));
    }

    public async Task<ServiceResult<UserDto>> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<UserDto>.Failure(
                "Customers are not permitted to modify other users.",
                ServiceErrorType.Forbidden);
        }

        var user = await _userRepository.GetByIdAsync(id);
        if (user is null)
        {
            return ServiceResult<UserDto>.Failure(
                "User not found.",
                ServiceErrorType.NotFound);
        }

        Guid? targetZoneId = request.ZoneId;
        if (actorRole == UserRole.ZoneAdmin)
        {
            if (actorZoneId is not Guid adminZoneId ||
                user.Role != UserRole.Customer ||
                user.ZoneId != adminZoneId)
            {
                return ServiceResult<UserDto>.Failure(
                    "ZoneAdmins can only update Customers within their own zone.",
                    ServiceErrorType.Forbidden);
            }

            if (request.Role != UserRole.Customer ||
                (request.ZoneId.HasValue && request.ZoneId.Value != adminZoneId))
            {
                return ServiceResult<UserDto>.Failure(
                    "ZoneAdmins cannot change a Customer's role or transfer zones.",
                    ServiceErrorType.Forbidden);
            }

            targetZoneId = adminZoneId;
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(email, id))
        {
            return ServiceResult<UserDto>.Failure(
                $"A user with email '{email}' already exists.",
                ServiceErrorType.Conflict);
        }

        var (zone, zoneError) = await ValidateZoneForRoleAsync(request.Role, targetZoneId);
        if (zoneError is not null)
            return zoneError;

        var previousRole = user.Role;
        var previousZoneId = user.ZoneId;

        user.FullName = request.FullName.Trim();
        user.Email = email;
        user.Phone = request.Phone.Trim();
        user.Role = request.Role;
        user.ZoneId = targetZoneId;
        user.Zone = zone;

        var syncResult = await _authService.SyncAccountAsync(user);
        if (!syncResult.Succeeded)
        {
            return ServiceResult<UserDto>.Failure(
                syncResult.ErrorMessage ?? "Failed to synchronize Identity account.",
                syncResult.ErrorType);
        }

        await _userRepository.UpdateAsync(user);

        if (previousRole == UserRole.ZoneAdmin &&
            (user.Role != UserRole.ZoneAdmin || previousZoneId != user.ZoneId))
        {
            await UnassignFromZoneIfAdminAsync(user.Id);
        }

        var resource = user.Role == UserRole.Customer ? "Customer" : "User";
        await _auditLogService.LogAsync(actorUserId, "Update", resource, "Success");

        return ServiceResult<UserDto>.Success(MapToDto(user));
    }

    public async Task<ServiceResult<UserDto>> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult<UserDto>.Failure(
                "User not found.",
                ServiceErrorType.NotFound);
        }

        if (user.Status != UserStatus.Active)
        {
            return ServiceResult<UserDto>.Failure(
                "Inactive accounts cannot update their profile.",
                ServiceErrorType.Forbidden);
        }

        user.FullName = request.FullName.Trim();
        user.Phone = request.Phone.Trim();

        var syncResult = await _authService.SyncAccountAsync(user);
        if (!syncResult.Succeeded)
        {
            return ServiceResult<UserDto>.Failure(
                syncResult.ErrorMessage ?? "Failed to synchronize profile.",
                syncResult.ErrorType);
        }

        await _userRepository.UpdateAsync(user);
        await _auditLogService.LogAsync(userId, "UpdateProfile", "User", "Success");

        return ServiceResult<UserDto>.Success(MapToDto(user));
    }

    public async Task<ServiceResult<UserDto>> SetStatusAsync(
        Guid id,
        UserStatus status,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<UserDto>.Failure(
                "Customers are not permitted to change account status.",
                ServiceErrorType.Forbidden);
        }

        if (status == UserStatus.Inactive && actorUserId == id)
        {
            return ServiceResult<UserDto>.Failure(
                "You cannot deactivate your own account.",
                ServiceErrorType.Validation);
        }

        var user = await _userRepository.GetByIdAsync(id);
        if (user is null)
        {
            return ServiceResult<UserDto>.Failure(
                "User not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.ZoneAdmin &&
            (actorZoneId is not Guid adminZoneId ||
             user.Role != UserRole.Customer ||
             user.ZoneId != adminZoneId))
        {
            return ServiceResult<UserDto>.Failure(
                "ZoneAdmins can only manage Customer status within their own zone.",
                ServiceErrorType.Forbidden);
        }

        if (user.Status == status)
            return ServiceResult<UserDto>.Success(MapToDto(user));

        user.Status = status;
        await _userRepository.UpdateAsync(user);

        if (status == UserStatus.Inactive)
        {
            await _authService.RevokeUserSessionsAsync(user.Id);
            if (user.Role == UserRole.ZoneAdmin)
            {
                await UnassignFromZoneIfAdminAsync(user.Id);
            }
        }

        var resource = user.Role == UserRole.Customer ? "Customer" : "User";
        var action = status == UserStatus.Active ? "Activate" : "Deactivate";
        await _auditLogService.LogAsync(actorUserId, action, resource, "Success");

        return ServiceResult<UserDto>.Success(MapToDto(user));
    }

    private async Task<(Zone? Zone, ServiceResult<UserDto>? Error)> ValidateZoneForRoleAsync(
        UserRole role,
        Guid? zoneId)
    {
        if (role == UserRole.EnterpriseAdmin)
        {
            if (zoneId.HasValue)
            {
                return (null, ServiceResult<UserDto>.Failure(
                    "EnterpriseAdmin accounts cannot be assigned to a specific zone.",
                    ServiceErrorType.Validation));
            }

            return (null, null);
        }

        if (!zoneId.HasValue)
        {
            return (null, ServiceResult<UserDto>.Failure(
                "A zone must be selected for ZoneAdmin and Customer accounts.",
                ServiceErrorType.Validation));
        }

        var zone = await _zoneRepository.GetByIdAsync(zoneId.Value);
        if (zone is null)
        {
            return (null, ServiceResult<UserDto>.Failure(
                "Selected zone was not found.",
                ServiceErrorType.NotFound));
        }

        if (!zone.IsActive)
        {
            return (null, ServiceResult<UserDto>.Failure(
                "Cannot assign a user to an inactive zone.",
                ServiceErrorType.Validation));
        }

        return (zone, null);
    }

    private async Task UnassignFromZoneIfAdminAsync(Guid adminUserId)
    {
        var assignedZoneSummary = await _zoneRepository.GetByAdminIdAsync(adminUserId);
        if (assignedZoneSummary is null)
            return;

        var trackedZone = await _zoneRepository.GetByIdAsync(assignedZoneSummary.Id);
        if (trackedZone is null)
            return;

        trackedZone.AssignedAdminId = null;
        await _zoneRepository.UpdateAsync(trackedZone);
    }

    private static UserDto MapToDto(User user)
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