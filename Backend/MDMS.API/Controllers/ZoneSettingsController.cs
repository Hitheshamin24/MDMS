using MDMS.API.Extensions;
using MDMS.Application.DTOs.Settings;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "AdminAccess")]
[ApiController]
[Route("api/[controller]")]
public class ZoneSettingsController : ControllerBase
{
    private readonly IZoneSettingsService _zoneSettingsService;
    private readonly ICurrentUserService _currentUser;

    public ZoneSettingsController(
        IZoneSettingsService zoneSettingsService,
        ICurrentUserService currentUser)
    {
        _zoneSettingsService = zoneSettingsService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
        {
            var settings = await _zoneSettingsService.GetAllAsync();
            return Ok(settings);
        }

        if (_currentUser.ZoneId is not Guid zoneId)
            return Forbid();

        var zoneSettings = await _zoneSettingsService.GetByZoneIdAsync(zoneId);
        return Ok(zoneSettings is null
            ? Array.Empty<ZoneSettingsDto>()
            : new[] { zoneSettings });
    }

    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetByZone(Guid zoneId)
    {
        if (_currentUser.IsZoneAdmin && _currentUser.ZoneId != zoneId)
            return Forbid();

        var settings =
            await _zoneSettingsService.GetByZoneIdAsync(zoneId);

        if (settings is null)
            return NotFound();

        return Ok(settings);
    }

    [HttpPut("zone/{zoneId:guid}")]
    public async Task<IActionResult> UpdateByZone(
        Guid zoneId,
        [FromBody] UpdateZoneSettingsRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _zoneSettingsService.UpdateByZoneIdAsync(
            zoneId,
            request,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }
}