using System.ComponentModel.DataAnnotations;
using System.Globalization;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Csv;
using MDMS.Application.DTOs.Meters;
using MDMS.Application.DTOs.Users;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class CsvService : ICsvService
{
    private static readonly EmailAddressAttribute EmailValidator = new();

    private readonly IUserRepository _userRepository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IMeterRepository _meterRepository;
    private readonly IUserService _userService;
    private readonly IMeterService _meterService;
    private readonly IAuditLogService _auditLogService;

    public CsvService(
        IUserRepository userRepository,
        IZoneRepository zoneRepository,
        IMeterRepository meterRepository,
        IUserService userService,
        IMeterService meterService,
        IAuditLogService auditLogService)
    {
        _userRepository = userRepository;
        _zoneRepository = zoneRepository;
        _meterRepository = meterRepository;
        _userService = userService;
        _meterService = meterService;
        _auditLogService = auditLogService;
    }

    public async Task<ServiceResult<CsvImportResult<CustomerCsvRowDto>>> PreviewCustomersAsync(
        Stream csvStream,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<CsvImportResult<CustomerCsvRowDto>>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        var result = await ValidateCustomerCsvAsync(csvStream, actorRole, actorZoneId, isPreview: true);
        return ServiceResult<CsvImportResult<CustomerCsvRowDto>>.Success(result);
    }

    public async Task<ServiceResult<CsvImportResult<CustomerCsvRowDto>>> ImportCustomersAsync(
        Stream csvStream,
        bool sendPasswordSetupEmails,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<CsvImportResult<CustomerCsvRowDto>>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        var result = await ValidateCustomerCsvAsync(csvStream, actorRole, actorZoneId, isPreview: false);

        foreach (var row in result.Rows.Where(r => r.IsValid && r.Data is not null))
        {
            var data = row.Data!;
            var createResult = await _userService.CreateAsync(
                new CreateUserRequest
                {
                    FullName = data.FullName,
                    Email = data.Email,
                    Phone = data.Phone,
                    Role = UserRole.Customer,
                    ZoneId = data.ZoneId,
                    SendPasswordSetupEmail = sendPasswordSetupEmails
                },
                actorUserId,
                actorRole,
                actorZoneId);

            if (createResult.Succeeded)
            {
                result.ImportedCount++;
            }
            else
            {
                row.Errors.Add(createResult.ErrorMessage ?? "Import failed.");
            }
        }

        result.ValidCount = result.Rows.Count(r => r.IsValid);
        result.InvalidCount = result.Rows.Count(r => !r.IsValid);

        await _auditLogService.LogAsync(actorUserId, "CsvImport", "Customer", "Success");

        return ServiceResult<CsvImportResult<CustomerCsvRowDto>>.Success(result);
    }

    public async Task<ServiceResult<CsvImportResult<MeterCsvRowDto>>> PreviewMetersAsync(
        Stream csvStream,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<CsvImportResult<MeterCsvRowDto>>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        var result = await ValidateMeterCsvAsync(csvStream, actorRole, actorZoneId, isPreview: true);
        return ServiceResult<CsvImportResult<MeterCsvRowDto>>.Success(result);
    }

    public async Task<ServiceResult<CsvImportResult<MeterCsvRowDto>>> ImportMetersAsync(
        Stream csvStream,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<CsvImportResult<MeterCsvRowDto>>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        var result = await ValidateMeterCsvAsync(csvStream, actorRole, actorZoneId, isPreview: false);

        foreach (var row in result.Rows.Where(r => r.IsValid && r.Data is not null))
        {
            var data = row.Data!;
            var createResult = await _meterService.CreateAsync(
                new CreateMeterRequest
                {
                    MeterNumber = data.MeterNumber,
                    CustomerId = data.CustomerId!.Value,
                    ZoneId = data.ZoneId,
                    InstalledDate = data.InstalledDate,
                    TariffCategory = data.TariffCategory,
                    Status = data.Status
                },
                actorUserId,
                actorRole,
                actorZoneId);

            if (createResult.Succeeded)
            {
                result.ImportedCount++;
            }
            else
            {
                row.Errors.Add(createResult.ErrorMessage ?? "Import failed.");
            }
        }

        result.ValidCount = result.Rows.Count(r => r.IsValid);
        result.InvalidCount = result.Rows.Count(r => !r.IsValid);

        await _auditLogService.LogAsync(actorUserId, "CsvImport", "Meter", "Success");

        return ServiceResult<CsvImportResult<MeterCsvRowDto>>.Success(result);
    }

    public async Task<ServiceResult<byte[]>> ExportCustomersAsync(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId,
        Guid? filterZoneId = null)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<byte[]>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        IEnumerable<User> customers;
        if (actorRole == UserRole.ZoneAdmin)
        {
            if (actorZoneId is not Guid adminZoneId)
                return ServiceResult<byte[]>.Failure("ZoneAdmin must be assigned to a zone.", ServiceErrorType.Forbidden);

            if (filterZoneId.HasValue && filterZoneId.Value != adminZoneId)
                return ServiceResult<byte[]>.Failure("ZoneAdmins can only export their assigned zone.", ServiceErrorType.Forbidden);

            customers = await _userRepository.GetCustomersByZoneIdAsync(adminZoneId);
        }
        else
        {
            customers = filterZoneId.HasValue
                ? await _userRepository.GetCustomersByZoneIdAsync(filterZoneId.Value)
                : await _userRepository.GetCustomersAsync();
        }

        var bytes = CsvHelper.Write(
            ["Id", "FullName", "Email", "Phone", "ZoneId", "ZoneName", "Status"],
            customers,
            c =>
            [
                c.Id.ToString(),
                c.FullName,
                c.Email,
                c.Phone,
                c.ZoneId?.ToString(),
                c.Zone?.Name,
                c.Status.ToString()
            ]);

        await _auditLogService.LogAsync(actorUserId, "CsvExport", "Customer", "Success");

        return ServiceResult<byte[]>.Success(bytes);
    }

    public async Task<ServiceResult<byte[]>> ExportMetersAsync(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId,
        Guid? filterZoneId = null)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<byte[]>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        IEnumerable<Meter> meters;
        if (actorRole == UserRole.ZoneAdmin)
        {
            if (actorZoneId is not Guid adminZoneId)
                return ServiceResult<byte[]>.Failure("ZoneAdmin must be assigned to a zone.", ServiceErrorType.Forbidden);

            if (filterZoneId.HasValue && filterZoneId.Value != adminZoneId)
                return ServiceResult<byte[]>.Failure("ZoneAdmins can only export their assigned zone.", ServiceErrorType.Forbidden);

            meters = await _meterRepository.GetByZoneIdAsync(adminZoneId);
        }
        else
        {
            meters = filterZoneId.HasValue
                ? await _meterRepository.GetByZoneIdAsync(filterZoneId.Value)
                : await _meterRepository.GetAllAsync();
        }

        var bytes = CsvHelper.Write(
            ["Id", "MeterNumber", "CustomerEmail", "CustomerName", "ZoneId", "ZoneName", "InstalledDate", "TariffCategory", "Status"],
            meters,
            m =>
            [
                m.Id.ToString(),
                m.MeterNumber,
                m.Customer?.Email,
                m.Customer?.FullName,
                m.ZoneId.ToString(),
                m.Zone?.Name,
                m.InstalledDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                m.TariffCategory,
                m.Status.ToString()
            ]);

        await _auditLogService.LogAsync(actorUserId, "CsvExport", "Meter", "Success");

        return ServiceResult<byte[]>.Success(bytes);
    }

    public async Task<ServiceResult<BulkDeactivateResult>> BulkDeactivateCustomersAsync(
        IReadOnlyList<Guid> customerIds,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<BulkDeactivateResult>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        var distinctIds = customerIds.Distinct().ToList();
        var results = new List<BulkDeactivateItemResult>(distinctIds.Count);

        foreach (var id in distinctIds)
        {
            var user = await _userRepository.GetByIdAsync(id);
            if (user is null)
            {
                results.Add(new BulkDeactivateItemResult
                {
                    Identifier = id.ToString(),
                    Succeeded = false,
                    Error = "Customer not found."
                });
                continue;
            }

            if (user.Role != UserRole.Customer)
            {
                results.Add(new BulkDeactivateItemResult
                {
                    Identifier = id.ToString(),
                    Succeeded = false,
                    Error = "Target user is not a Customer."
                });
                continue;
            }

            var op = await _userService.SetStatusAsync(
                id,
                UserStatus.Inactive,
                actorUserId,
                actorRole,
                actorZoneId);

            results.Add(new BulkDeactivateItemResult
            {
                Identifier = user.Email,
                Succeeded = op.Succeeded,
                Error = op.ErrorMessage
            });
        }

        return ServiceResult<BulkDeactivateResult>.Success(BuildBulkResult(results));
    }

    public async Task<ServiceResult<BulkDeactivateResult>> BulkDeactivateMetersAsync(
        IReadOnlyList<Guid> meterIds,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<BulkDeactivateResult>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        var distinctIds = meterIds.Distinct().ToList();
        var results = new List<BulkDeactivateItemResult>(distinctIds.Count);

        foreach (var id in distinctIds)
        {
            var op = await _meterService.SetStatusAsync(
                id,
                MeterStatus.Inactive,
                actorUserId,
                actorRole,
                actorZoneId);

            results.Add(new BulkDeactivateItemResult
            {
                Identifier = id.ToString(),
                Succeeded = op.Succeeded,
                Error = op.ErrorMessage
            });
        }

        return ServiceResult<BulkDeactivateResult>.Success(BuildBulkResult(results));
    }

    public async Task<ServiceResult<BulkDeactivateResult>> BulkDeactivateCustomersFromCsvAsync(
        Stream csvStream,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<BulkDeactivateResult>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        var rawRows = CsvHelper.Parse(csvStream, out _);
        var users = (await _userRepository.GetCustomersAsync())
            .ToDictionary(u => u.Email.Trim().ToLowerInvariant(), u => u);

        var results = new List<BulkDeactivateItemResult>();
        foreach (var raw in rawRows)
        {
            var email = GetValue(raw, "Email", "CustomerEmail").Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(email))
            {
                results.Add(new BulkDeactivateItemResult
                {
                    Identifier = "(empty)",
                    Succeeded = false,
                    Error = "Email is required."
                });
                continue;
            }

            if (!users.TryGetValue(email, out var customer))
            {
                results.Add(new BulkDeactivateItemResult
                {
                    Identifier = email,
                    Succeeded = false,
                    Error = "Customer not found."
                });
                continue;
            }

            var op = await _userService.SetStatusAsync(
                customer.Id,
                UserStatus.Inactive,
                actorUserId,
                actorRole,
                actorZoneId);

            results.Add(new BulkDeactivateItemResult
            {
                Identifier = email,
                Succeeded = op.Succeeded,
                Error = op.ErrorMessage
            });
        }

        return ServiceResult<BulkDeactivateResult>.Success(BuildBulkResult(results));
    }

    public async Task<ServiceResult<BulkDeactivateResult>> BulkDeactivateMetersFromCsvAsync(
        Stream csvStream,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
            return ServiceResult<BulkDeactivateResult>.Failure("Forbidden.", ServiceErrorType.Forbidden);

        var rawRows = CsvHelper.Parse(csvStream, out _);
        var meters = (await _meterRepository.GetAllAsync())
            .ToDictionary(m => m.MeterNumber.Trim().ToLowerInvariant(), m => m);

        var results = new List<BulkDeactivateItemResult>();
        foreach (var raw in rawRows)
        {
            var meterNumber = GetValue(raw, "MeterNumber").Trim();
            if (string.IsNullOrWhiteSpace(meterNumber))
            {
                results.Add(new BulkDeactivateItemResult
                {
                    Identifier = "(empty)",
                    Succeeded = false,
                    Error = "MeterNumber is required."
                });
                continue;
            }

            if (!meters.TryGetValue(meterNumber.ToLowerInvariant(), out var meter))
            {
                results.Add(new BulkDeactivateItemResult
                {
                    Identifier = meterNumber,
                    Succeeded = false,
                    Error = "Meter not found."
                });
                continue;
            }

            var op = await _meterService.SetStatusAsync(
                meter.Id,
                MeterStatus.Inactive,
                actorUserId,
                actorRole,
                actorZoneId);

            results.Add(new BulkDeactivateItemResult
            {
                Identifier = meterNumber,
                Succeeded = op.Succeeded,
                Error = op.ErrorMessage
            });
        }

        return ServiceResult<BulkDeactivateResult>.Success(BuildBulkResult(results));
    }

    private async Task<CsvImportResult<CustomerCsvRowDto>> ValidateCustomerCsvAsync(
        Stream csvStream,
        UserRole actorRole,
        Guid? actorZoneId,
        bool isPreview)
    {
        var rawRows = CsvHelper.Parse(csvStream, out var headers);
        var zones = (await _zoneRepository.GetAllAsync()).ToList();
        var zonesById = zones.ToDictionary(z => z.Id);
        var zonesByName = zones.ToDictionary(z => z.Name.Trim(), StringComparer.OrdinalIgnoreCase);

        var existingEmails = (await _userRepository.GetAllAsync())
            .Select(u => u.Email.Trim().ToLowerInvariant())
            .ToHashSet();

        var seenInCsv = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var validatedRows = new List<CsvRowValidationResult<CustomerCsvRowDto>>(rawRows.Count);

        for (int i = 0; i < rawRows.Count; i++)
        {
            var raw = rawRows[i];
            var errors = new List<string>();

            var fullName = GetValue(raw, "FullName", "Name");
            var email = GetValue(raw, "Email").Trim().ToLowerInvariant();
            var phone = GetValue(raw, "Phone", "PhoneNumber");
            var zoneIdRaw = GetValue(raw, "ZoneId");
            var zoneNameRaw = GetValue(raw, "ZoneName", "Zone");

            if (fullName.Length is < 2 or > 100)
                errors.Add("FullName must be between 2 and 100 characters.");

            if (string.IsNullOrWhiteSpace(email) || !EmailValidator.IsValid(email))
                errors.Add("A valid Email is required.");
            else if (existingEmails.Contains(email))
                errors.Add($"Email '{email}' already exists in the system.");
            else if (!seenInCsv.Add(email))
                errors.Add($"Duplicate email '{email}' found in CSV.");

            if (phone.Length is < 7 or > 20)
                errors.Add("Phone must be between 7 and 20 characters.");

            Zone? resolvedZone = ResolveZone(zoneIdRaw, zoneNameRaw, zonesById, zonesByName, actorRole, actorZoneId, errors);

            validatedRows.Add(new CsvRowValidationResult<CustomerCsvRowDto>
            {
                RowNumber = i + 2,
                Errors = errors,
                Data = new CustomerCsvRowDto
                {
                    FullName = fullName,
                    Email = email,
                    Phone = phone,
                    ZoneId = resolvedZone?.Id,
                    ZoneName = resolvedZone?.Name ?? zoneNameRaw
                }
            });
        }

        return new CsvImportResult<CustomerCsvRowDto>
        {
            TotalRows = validatedRows.Count,
            ValidCount = validatedRows.Count(r => r.IsValid),
            InvalidCount = validatedRows.Count(r => !r.IsValid),
            IsPreview = isPreview,
            Headers = headers,
            Rows = validatedRows
        };
    }

    private async Task<CsvImportResult<MeterCsvRowDto>> ValidateMeterCsvAsync(
        Stream csvStream,
        UserRole actorRole,
        Guid? actorZoneId,
        bool isPreview)
    {
        var rawRows = CsvHelper.Parse(csvStream, out var headers);
        var zones = (await _zoneRepository.GetAllAsync()).ToList();
        var zonesById = zones.ToDictionary(z => z.Id);
        var zonesByName = zones.ToDictionary(z => z.Name.Trim(), StringComparer.OrdinalIgnoreCase);

        var customers = (await _userRepository.GetCustomersAsync()).ToList();
        var customersById = customers.ToDictionary(c => c.Id);
        var customersByEmail = customers.ToDictionary(c => c.Email.Trim().ToLowerInvariant());

        var existingMeters = (await _meterRepository.GetAllAsync())
            .Select(m => m.MeterNumber.Trim().ToLowerInvariant())
            .ToHashSet();

        var seenInCsv = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var validatedRows = new List<CsvRowValidationResult<MeterCsvRowDto>>(rawRows.Count);

        for (int i = 0; i < rawRows.Count; i++)
        {
            var raw = rawRows[i];
            var errors = new List<string>();

            var meterNumber = GetValue(raw, "MeterNumber");
            var customerIdRaw = GetValue(raw, "CustomerId");
            var customerEmail = GetValue(raw, "CustomerEmail", "Email").Trim().ToLowerInvariant();
            var zoneIdRaw = GetValue(raw, "ZoneId");
            var zoneNameRaw = GetValue(raw, "ZoneName", "Zone");
            var installedDateRaw = GetValue(raw, "InstalledDate");
            var tariffCategory = GetValue(raw, "TariffCategory");
            var statusRaw = GetValue(raw, "Status");

            if (meterNumber.Length is < 3 or > 50)
                errors.Add("MeterNumber must be between 3 and 50 characters.");
            else if (existingMeters.Contains(meterNumber.ToLowerInvariant()))
                errors.Add($"MeterNumber '{meterNumber}' already exists.");
            else if (!seenInCsv.Add(meterNumber))
                errors.Add($"Duplicate MeterNumber '{meterNumber}' found in CSV.");

            User? customer = null;
            if (!string.IsNullOrWhiteSpace(customerIdRaw) && Guid.TryParse(customerIdRaw, out var parsedCustomerId))
                customersById.TryGetValue(parsedCustomerId, out customer);
            else if (!string.IsNullOrWhiteSpace(customerEmail))
                customersByEmail.TryGetValue(customerEmail, out customer);

            if (customer is null)
                errors.Add("Valid CustomerId or CustomerEmail matching an existing Customer is required.");
            else if (customer.Status != UserStatus.Active)
                errors.Add($"Customer '{customer.Email}' is inactive.");

            Zone? resolvedZone = null;
            if (string.IsNullOrWhiteSpace(zoneIdRaw) && string.IsNullOrWhiteSpace(zoneNameRaw) && customer?.ZoneId is Guid custZoneId)
            {
                zonesById.TryGetValue(custZoneId, out resolvedZone);
                if (resolvedZone is null)
                    errors.Add("Customer's zone was not found.");
                else if (!resolvedZone.IsActive)
                    errors.Add($"Zone '{resolvedZone.Name}' is inactive.");
                else if (actorRole == UserRole.ZoneAdmin && resolvedZone.Id != actorZoneId)
                    errors.Add("ZoneAdmins can only import meters for customers in their assigned zone.");
            }
            else
            {
                resolvedZone = ResolveZone(zoneIdRaw, zoneNameRaw, zonesById, zonesByName, actorRole, actorZoneId, errors);
                if (customer is not null && resolvedZone is not null && customer.ZoneId != resolvedZone.Id)
                    errors.Add("Meter zone must match the assigned customer's zone.");
            }

            if (!DateTime.TryParse(installedDateRaw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var installedDate))
                errors.Add("A valid InstalledDate is required (e.g. yyyy-MM-dd).");

            if (tariffCategory.Length is < 2 or > 50)
                errors.Add("TariffCategory must be between 2 and 50 characters.");

            var status = MeterStatus.Active;
            if (!string.IsNullOrWhiteSpace(statusRaw) && !Enum.TryParse(statusRaw, ignoreCase: true, out status))
                errors.Add($"Invalid MeterStatus '{statusRaw}'.");

            validatedRows.Add(new CsvRowValidationResult<MeterCsvRowDto>
            {
                RowNumber = i + 2,
                Errors = errors,
                Data = new MeterCsvRowDto
                {
                    MeterNumber = meterNumber,
                    CustomerId = customer?.Id,
                    CustomerEmail = customer?.Email ?? customerEmail,
                    ZoneId = resolvedZone?.Id,
                    ZoneName = resolvedZone?.Name ?? zoneNameRaw,
                    InstalledDate = installedDate,
                    TariffCategory = tariffCategory,
                    Status = status
                }
            });
        }

        return new CsvImportResult<MeterCsvRowDto>
        {
            TotalRows = validatedRows.Count,
            ValidCount = validatedRows.Count(r => r.IsValid),
            InvalidCount = validatedRows.Count(r => !r.IsValid),
            IsPreview = isPreview,
            Headers = headers,
            Rows = validatedRows
        };
    }

    private static Zone? ResolveZone(
        string zoneIdRaw,
        string zoneNameRaw,
        Dictionary<Guid, Zone> zonesById,
        Dictionary<string, Zone> zonesByName,
        UserRole actorRole,
        Guid? actorZoneId,
        List<string> errors)
    {
        Zone? resolved = null;

        if (!string.IsNullOrWhiteSpace(zoneIdRaw))
        {
            if (Guid.TryParse(zoneIdRaw, out var parsedZoneId))
                zonesById.TryGetValue(parsedZoneId, out resolved);
        }
        else if (!string.IsNullOrWhiteSpace(zoneNameRaw))
        {
            zonesByName.TryGetValue(zoneNameRaw.Trim(), out resolved);
        }
        else if (actorRole == UserRole.ZoneAdmin && actorZoneId is Guid defaultZoneId)
        {
            zonesById.TryGetValue(defaultZoneId, out resolved);
        }

        if (resolved is null)
        {
            errors.Add("Valid ZoneId or ZoneName is required.");
            return null;
        }

        if (!resolved.IsActive)
            errors.Add($"Zone '{resolved.Name}' is inactive.");

        if (actorRole == UserRole.ZoneAdmin && (!actorZoneId.HasValue || resolved.Id != actorZoneId.Value))
            errors.Add("ZoneAdmins can only target their own assigned zone.");

        return resolved;
    }

    private static string GetValue(Dictionary<string, string> row, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (row.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val))
                return val.Trim();
        }

        return string.Empty;
    }

    private static BulkDeactivateResult BuildBulkResult(List<BulkDeactivateItemResult> results)
    {
        return new BulkDeactivateResult
        {
            RequestedCount = results.Count,
            DeactivatedCount = results.Count(r => r.Succeeded),
            FailedCount = results.Count(r => !r.Succeeded),
            Results = results
        };
    }
}
