using MDMS.Application.Common;
using MDMS.Application.DTOs.Zones;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class ZoneService : IZoneService
{
    private readonly IZoneRepository _zoneRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogService _auditLogService;

    public ZoneService(
        IZoneRepository zoneRepository,
        IUserRepository userRepository,
        IAuditLogService auditLogService)
    {
        _zoneRepository = zoneRepository;
        _userRepository = userRepository;
        _auditLogService = auditLogService;
    }

    public async Task<ZoneDto?> GetByIdAsync(Guid id)
    {
        var zone = await _zoneRepository.GetByIdAsync(id);

        if (zone is null)
            return null;

        return MapToDto(zone);
    }

    public async Task<IEnumerable<ZoneDto>> GetAllAsync()
    {
        var zones = await _zoneRepository.GetAllAsync();

        return zones.Select(MapToDto);
    }

    public async Task<PagedResult<ZoneDto>> GetPagedAsync(ZoneQueryRequest query, Guid? scopedZoneId = null)
    {
        var paged = await _zoneRepository.GetPagedAsync(query, scopedZoneId);

        return PagedResult<ZoneDto>.Create(
            paged.Items.Select(MapToDto).ToList(),
            paged.TotalCount,
            paged.Page,
            paged.PageSize);
    }

    public async Task<ZoneDto?> GetByAdminIdAsync(Guid adminId)
    {
        var zone = await _zoneRepository.GetByAdminIdAsync(adminId);

        if (zone is null)
            return null;

        return MapToDto(zone);
    }

    public async Task<ServiceResult<ZoneDto>> CreateAsync(CreateZoneRequest request, Guid? actorUserId)
    {
        var name = request.Name.Trim();
        var location = request.Location.Trim();
        var pincode = request.Pincode.Trim();
        var description = request.Description?.Trim() ?? string.Empty;

        if (await _zoneRepository.ExistsByNameAsync(name))
        {
            return ServiceResult<ZoneDto>.Failure(
                $"A zone named '{name}' already exists.",
                ServiceErrorType.Conflict);
        }

        var (admin, validationError) = await ValidateAssignedAdminAsync(request.AssignedAdminId, null);
        if (validationError is not null)
            return validationError;

        var zone = new Zone
        {
            Name = name,
            Location = location,
            Pincode = pincode,
            Description = description,
            AssignedAdminId = admin?.Id,
            IsActive = true
        };

        zone.Settings = new ZoneSettings
        {
            ZoneId = zone.Id,
            HighConsumptionThreshold = 300m,
            LowConsumptionThreshold = 20m,
            AbnormalReadingFrequencyMinutes = 60,
            InactiveMeterDurationDays = 30,
            EmailNotificationsEnabled = true,
            SmsNotificationsEnabled = true
        };

        await _zoneRepository.AddAsync(zone);

        if (admin is not null && admin.ZoneId != zone.Id)
        {
            admin.ZoneId = zone.Id;
            await _userRepository.UpdateAsync(admin);
        }

        zone.AssignedAdmin = admin;
        await _auditLogService.LogAsync(actorUserId, "Create", "Zone", "Success");

        return ServiceResult<ZoneDto>.Success(MapToDto(zone));
    }

    public async Task<ServiceResult<ZoneDto>> UpdateAsync(Guid id, UpdateZoneRequest request, Guid? actorUserId)
    {
        var zone = await _zoneRepository.GetByIdAsync(id);
        if (zone is null)
        {
            return ServiceResult<ZoneDto>.Failure(
                "Zone not found.",
                ServiceErrorType.NotFound);
        }

        var name = request.Name.Trim();
        if (await _zoneRepository.ExistsByNameAsync(name, id))
        {
            return ServiceResult<ZoneDto>.Failure(
                $"A zone named '{name}' already exists.",
                ServiceErrorType.Conflict);
        }

        var (newAdmin, validationError) = await ValidateAssignedAdminAsync(request.AssignedAdminId, id);
        if (validationError is not null)
            return validationError;

        var previousAdminId = zone.AssignedAdminId;

        zone.Name = name;
        zone.Location = request.Location.Trim();
        zone.Pincode = request.Pincode.Trim();
        zone.Description = request.Description?.Trim() ?? string.Empty;
        zone.AssignedAdminId = newAdmin?.Id;
        zone.AssignedAdmin = newAdmin;

        await _zoneRepository.UpdateAsync(zone);

        if (previousAdminId.HasValue && previousAdminId.Value != newAdmin?.Id)
        {
            var previousAdmin = await _userRepository.GetByIdAsync(previousAdminId.Value);
            if (previousAdmin is not null && previousAdmin.ZoneId == zone.Id)
            {
                previousAdmin.ZoneId = null;
                await _userRepository.UpdateAsync(previousAdmin);
            }
        }

        if (newAdmin is not null && newAdmin.ZoneId != zone.Id)
        {
            newAdmin.ZoneId = zone.Id;
            await _userRepository.UpdateAsync(newAdmin);
        }

        await _auditLogService.LogAsync(actorUserId, "Update", "Zone", "Success");

        return ServiceResult<ZoneDto>.Success(MapToDto(zone));
    }

    public async Task<ServiceResult<ZoneDto>> SetActiveStatusAsync(Guid id, bool isActive, Guid? actorUserId)
    {
        var zone = await _zoneRepository.GetByIdAsync(id);
        if (zone is null)
        {
            return ServiceResult<ZoneDto>.Failure(
                "Zone not found.",
                ServiceErrorType.NotFound);
        }

        if (zone.IsActive == isActive)
            return ServiceResult<ZoneDto>.Success(MapToDto(zone));

        if (!isActive && await _zoneRepository.HasActiveMetersAsync(id))
        {
            return ServiceResult<ZoneDto>.Failure(
                "Cannot deactivate a zone that still has active meters.",
                ServiceErrorType.Conflict);
        }

        zone.IsActive = isActive;
        await _zoneRepository.UpdateAsync(zone);

        await _auditLogService.LogAsync(
            actorUserId,
            isActive ? "Activate" : "Deactivate",
            "Zone",
            "Success");

        return ServiceResult<ZoneDto>.Success(MapToDto(zone));
    }

    private async Task<(User? Admin, ServiceResult<ZoneDto>? Error)> ValidateAssignedAdminAsync(
        Guid? assignedAdminId,
        Guid? excludeZoneId)
    {
        if (!assignedAdminId.HasValue)
            return (null, null);

        var admin = await _userRepository.GetByIdAsync(assignedAdminId.Value);
        if (admin is null)
        {
            return (null, ServiceResult<ZoneDto>.Failure(
                "Assigned admin user was not found.",
                ServiceErrorType.NotFound));
        }

        if (admin.Role != UserRole.ZoneAdmin)
        {
            return (null, ServiceResult<ZoneDto>.Failure(
                "Assigned user must have the ZoneAdmin role.",
                ServiceErrorType.Validation));
        }

        if (admin.Status != UserStatus.Active)
        {
            return (null, ServiceResult<ZoneDto>.Failure(
                "Assigned ZoneAdmin must be active.",
                ServiceErrorType.Validation));
        }

        var existingZone = await _zoneRepository.GetByAdminIdAsync(admin.Id);
        if (existingZone is not null && (!excludeZoneId.HasValue || existingZone.Id != excludeZoneId.Value))
        {
            return (null, ServiceResult<ZoneDto>.Failure(
                "This ZoneAdmin is already assigned to another zone.",
                ServiceErrorType.Conflict));
        }

        return (admin, null);
    }

    private static ZoneDto MapToDto(Zone zone)
    {
        return new ZoneDto
        {
            Id = zone.Id,
            Name = zone.Name,
            Location = zone.Location,
            Pincode = zone.Pincode,
            Description = zone.Description,
            AssignedAdminId = zone.AssignedAdminId,
            AssignedAdminName = zone.AssignedAdmin?.FullName,
            IsActive = zone.IsActive
        };
    }
}