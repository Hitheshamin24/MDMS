using MDMS.Application.Common;
using MDMS.Application.DTOs.Meters;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class MeterService : IMeterService
{
    private readonly IMeterRepository _meterRepository;
    private readonly IUserRepository _userRepository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IAuditLogService _auditLogService;

    public MeterService(
        IMeterRepository meterRepository,
        IUserRepository userRepository,
        IZoneRepository zoneRepository,
        IAuditLogService auditLogService)
    {
        _meterRepository = meterRepository;
        _userRepository = userRepository;
        _zoneRepository = zoneRepository;
        _auditLogService = auditLogService;
    }

    public async Task<MeterDto?> GetByIdAsync(Guid id)
    {
        var meter = await _meterRepository.GetByIdAsync(id);

        return meter is null ? null : MapToDto(meter);
    }

    public async Task<IEnumerable<MeterDto>> GetAllAsync()
    {
        var meters = await _meterRepository.GetAllAsync();

        return meters.Select(MapToDto);
    }

    public async Task<PagedResult<MeterDto>> GetPagedAsync(MeterQueryRequest query)
    {
        var paged = await _meterRepository.GetPagedAsync(query);

        return PagedResult<MeterDto>.Create(
            paged.Items.Select(MapToDto).ToList(),
            paged.TotalCount,
            paged.Page,
            paged.PageSize);
    }

    public async Task<IEnumerable<MeterDto>> GetByCustomerIdAsync(Guid customerId)
    {
        var meters = await _meterRepository.GetByCustomerIdAsync(customerId);

        return meters.Select(MapToDto);
    }

    public async Task<IEnumerable<MeterDto>> GetByZoneIdAsync(Guid zoneId)
    {
        var meters = await _meterRepository.GetByZoneIdAsync(zoneId);

        return meters.Select(MapToDto);
    }

    public async Task<ServiceResult<MeterDto>> CreateAsync(
        CreateMeterRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<MeterDto>.Failure(
                "Customers are not permitted to create meters.",
                ServiceErrorType.Forbidden);
        }

        var meterNumber = request.MeterNumber.Trim();
        if (await _meterRepository.ExistsByMeterNumberAsync(meterNumber))
        {
            return ServiceResult<MeterDto>.Failure(
                $"A meter with number '{meterNumber}' already exists.",
                ServiceErrorType.Conflict);
        }

        var (customer, zone, validationError) = await ValidateCustomerAndZoneAsync(
            request.CustomerId,
            request.ZoneId,
            actorRole,
            actorZoneId,
            requireActiveCustomer: true);

        if (validationError is not null)
            return validationError;

        var meter = new Meter
        {
            MeterNumber = meterNumber,
            CustomerId = customer!.Id,
            ZoneId = zone!.Id,
            Status = request.Status,
            InstalledDate = NormalizeToUtc(request.InstalledDate),
            TariffCategory = request.TariffCategory.Trim(),
            Customer = customer,
            Zone = zone
        };

        await _meterRepository.AddAsync(meter);
        await _auditLogService.LogAsync(actorUserId, "Create", "Meter", "Success");

        return ServiceResult<MeterDto>.Success(MapToDto(meter));
    }

    public async Task<ServiceResult<MeterDto>> UpdateAsync(
        Guid id,
        UpdateMeterRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<MeterDto>.Failure(
                "Customers are not permitted to update meters.",
                ServiceErrorType.Forbidden);
        }

        var meter = await _meterRepository.GetByIdAsync(id);
        if (meter is null)
        {
            return ServiceResult<MeterDto>.Failure(
                "Meter not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.ZoneAdmin &&
            (actorZoneId is not Guid adminZoneId || meter.ZoneId != adminZoneId))
        {
            return ServiceResult<MeterDto>.Failure(
                "ZoneAdmins can only update meters within their own zone.",
                ServiceErrorType.Forbidden);
        }

        var meterNumber = request.MeterNumber.Trim();
        if (await _meterRepository.ExistsByMeterNumberAsync(meterNumber, id))
        {
            return ServiceResult<MeterDto>.Failure(
                $"A meter with number '{meterNumber}' already exists.",
                ServiceErrorType.Conflict);
        }

        var (customer, zone, validationError) = await ValidateCustomerAndZoneAsync(
            request.CustomerId,
            request.ZoneId,
            actorRole,
            actorZoneId,
            requireActiveCustomer: meter.CustomerId != request.CustomerId);

        if (validationError is not null)
            return validationError;

        meter.MeterNumber = meterNumber;
        meter.CustomerId = customer!.Id;
        meter.ZoneId = zone!.Id;
        meter.Status = request.Status;
        meter.InstalledDate = NormalizeToUtc(request.InstalledDate);
        meter.TariffCategory = request.TariffCategory.Trim();
        meter.Customer = customer;
        meter.Zone = zone;

        await _meterRepository.UpdateAsync(meter);
        await _auditLogService.LogAsync(actorUserId, "Update", "Meter", "Success");

        return ServiceResult<MeterDto>.Success(MapToDto(meter));
    }

    public async Task<ServiceResult<MeterDto>> SetStatusAsync(
        Guid id,
        MeterStatus status,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<MeterDto>.Failure(
                "Customers are not permitted to change meter status.",
                ServiceErrorType.Forbidden);
        }

        var meter = await _meterRepository.GetByIdAsync(id);
        if (meter is null)
        {
            return ServiceResult<MeterDto>.Failure(
                "Meter not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.ZoneAdmin &&
            (actorZoneId is not Guid adminZoneId || meter.ZoneId != adminZoneId))
        {
            return ServiceResult<MeterDto>.Failure(
                "ZoneAdmins can only change meter status within their own zone.",
                ServiceErrorType.Forbidden);
        }

        if (meter.Status == status)
            return ServiceResult<MeterDto>.Success(MapToDto(meter));

        meter.Status = status;
        await _meterRepository.UpdateAsync(meter);

        var action = status switch
        {
            MeterStatus.Active => "Activate",
            MeterStatus.Inactive => "Deactivate",
            _ => "UpdateStatus"
        };

        await _auditLogService.LogAsync(actorUserId, action, "Meter", "Success");

        return ServiceResult<MeterDto>.Success(MapToDto(meter));
    }

    private async Task<(User? Customer, Zone? Zone, ServiceResult<MeterDto>? Error)> ValidateCustomerAndZoneAsync(
        Guid customerId,
        Guid? requestedZoneId,
        UserRole actorRole,
        Guid? actorZoneId,
        bool requireActiveCustomer)
    {
        var customer = await _userRepository.GetByIdAsync(customerId);
        if (customer is null)
        {
            return (null, null, ServiceResult<MeterDto>.Failure(
                "Assigned customer was not found.",
                ServiceErrorType.NotFound));
        }

        if (customer.Role != UserRole.Customer)
        {
            return (null, null, ServiceResult<MeterDto>.Failure(
                "Meters can only be assigned to Customer accounts.",
                ServiceErrorType.Validation));
        }

        if (requireActiveCustomer && customer.Status != UserStatus.Active)
        {
            return (null, null, ServiceResult<MeterDto>.Failure(
                "Cannot assign a meter to an inactive customer.",
                ServiceErrorType.Validation));
        }

        var targetZoneId = requestedZoneId ?? customer.ZoneId;
        if (!targetZoneId.HasValue)
        {
            return (null, null, ServiceResult<MeterDto>.Failure(
                "A zone must be specified for the meter.",
                ServiceErrorType.Validation));
        }

        if (actorRole == UserRole.ZoneAdmin)
        {
            if (actorZoneId is not Guid adminZoneId || targetZoneId.Value != adminZoneId)
            {
                return (null, null, ServiceResult<MeterDto>.Failure(
                    "ZoneAdmins can only manage meters within their own zone.",
                    ServiceErrorType.Forbidden));
            }
        }

        if (customer.ZoneId != targetZoneId.Value)
        {
            return (null, null, ServiceResult<MeterDto>.Failure(
                "Meter zone must match the assigned customer's zone.",
                ServiceErrorType.Validation));
        }

        var zone = await _zoneRepository.GetByIdAsync(targetZoneId.Value);
        if (zone is null)
        {
            return (null, null, ServiceResult<MeterDto>.Failure(
                "Selected zone was not found.",
                ServiceErrorType.NotFound));
        }

        if (!zone.IsActive)
        {
            return (null, null, ServiceResult<MeterDto>.Failure(
                "Cannot assign a meter to an inactive zone.",
                ServiceErrorType.Validation));
        }

        return (customer, zone, null);
    }

    private static DateTime NormalizeToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    private static MeterDto MapToDto(Meter meter)
    {
        return new MeterDto
        {
            Id = meter.Id,
            MeterNumber = meter.MeterNumber,
            CustomerId = meter.CustomerId,
            CustomerName = meter.Customer?.FullName,
            ZoneId = meter.ZoneId,
            ZoneName = meter.Zone?.Name,
            Status = meter.Status,
            InstalledDate = meter.InstalledDate,
            TariffCategory = meter.TariffCategory
        };
    }
}