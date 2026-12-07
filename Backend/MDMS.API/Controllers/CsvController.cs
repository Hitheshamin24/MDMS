using MDMS.API.Extensions;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Csv;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "AdminAccess")]
[ApiController]
[Route("api/[controller]")]
public class CsvController : ControllerBase
{
    private const long MaxCsvFileSizeBytes = 5 * 1024 * 1024;

    private readonly ICsvService _csvService;
    private readonly ICurrentUserService _currentUser;

    public CsvController(
        ICsvService csvService,
        ICurrentUserService currentUser)
    {
        _csvService = csvService;
        _currentUser = currentUser;
    }

    [HttpPost("customers/preview")]
    public Task<IActionResult> PreviewCustomers(IFormFile? file) =>
        RunWithCsvStreamAsync(file, (stream, role) =>
            _csvService.PreviewCustomersAsync(stream, role, _currentUser.ZoneId));

    [HttpPost("customers/import")]
    public Task<IActionResult> ImportCustomers(
        IFormFile? file,
        [FromQuery] bool sendPasswordSetupEmails = false) =>
        RunWithCsvStreamAsync(file, (stream, role) =>
            _csvService.ImportCustomersAsync(
                stream,
                sendPasswordSetupEmails,
                _currentUser.UserId,
                role,
                _currentUser.ZoneId));

    [HttpGet("customers/export")]
    public async Task<IActionResult> ExportCustomers([FromQuery] Guid? zoneId = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _csvService.ExportCustomersAsync(
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId,
            zoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return File(result.Data!, "text/csv", "customers-export.csv");
    }

    [HttpPost("customers/bulk-deactivate")]
    public async Task<IActionResult> BulkDeactivateCustomers([FromBody] BulkDeactivateRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _csvService.BulkDeactivateCustomersAsync(
            request.Ids,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [HttpPost("customers/bulk-deactivate-csv")]
    public Task<IActionResult> BulkDeactivateCustomersCsv(IFormFile? file) =>
        RunWithCsvStreamAsync(file, (stream, role) =>
            _csvService.BulkDeactivateCustomersFromCsvAsync(
                stream,
                _currentUser.UserId,
                role,
                _currentUser.ZoneId));

    [HttpPost("meters/preview")]
    public Task<IActionResult> PreviewMeters(IFormFile? file) =>
        RunWithCsvStreamAsync(file, (stream, role) =>
            _csvService.PreviewMetersAsync(stream, role, _currentUser.ZoneId));

    [HttpPost("meters/import")]
    public Task<IActionResult> ImportMeters(IFormFile? file) =>
        RunWithCsvStreamAsync(file, (stream, role) =>
            _csvService.ImportMetersAsync(
                stream,
                _currentUser.UserId,
                role,
                _currentUser.ZoneId));

    [HttpGet("meters/export")]
    public async Task<IActionResult> ExportMeters([FromQuery] Guid? zoneId = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _csvService.ExportMetersAsync(
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId,
            zoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return File(result.Data!, "text/csv", "meters-export.csv");
    }

    [HttpPost("meters/bulk-deactivate")]
    public async Task<IActionResult> BulkDeactivateMeters([FromBody] BulkDeactivateRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _csvService.BulkDeactivateMetersAsync(
            request.Ids,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [HttpPost("meters/bulk-deactivate-csv")]
    public Task<IActionResult> BulkDeactivateMetersCsv(IFormFile? file) =>
        RunWithCsvStreamAsync(file, (stream, role) =>
            _csvService.BulkDeactivateMetersFromCsvAsync(
                stream,
                _currentUser.UserId,
                role,
                _currentUser.ZoneId));

    private async Task<IActionResult> RunWithCsvStreamAsync<T>(
        IFormFile? file,
        Func<Stream, UserRole, Task<ServiceResult<T>>> action)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var validationError = ValidateCsvFile(file);
        if (validationError is not null)
            return BadRequest(new { message = validationError });

        await using var stream = file!.OpenReadStream();
        var result = await action(stream, actorRole);
        return this.ToActionResult(result);
    }

    private static string? ValidateCsvFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return "A non-empty CSV file is required.";

        if (file.Length > MaxCsvFileSizeBytes)
            return "CSV file size exceeds the 5 MB limit.";

        var extension = Path.GetExtension(file.FileName);
        if (!string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase))
            return "Only .csv files are supported.";

        return null;
    }
}
