using MDMS.Application.DTOs.Zones;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ZoneController : ControllerBase
{
    private readonly IZoneService _zoneService;
    private readonly ICurrentUserService _currentUser;

    public ZoneController(
        IZoneService zoneService,
        ICurrentUserService currentUser)
    {
        _zoneService = zoneService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
        {
            var zones = await _zoneService.GetAllAsync();
            return Ok(zones);
        }

        if (_currentUser.ZoneId is not Guid zoneId)
            return Ok(Array.Empty<ZoneDto>());

        var zone = await _zoneService.GetByIdAsync(zoneId);
        return Ok(zone is null ? Array.Empty<ZoneDto>() : new[] { zone });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (!_currentUser.IsEnterpriseAdmin && _currentUser.ZoneId != id)
            return Forbid();

        var zone = await _zoneService.GetByIdAsync(id);
        return zone is null ? NotFound() : Ok(zone);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("admin/{adminId:guid}")]
    public async Task<IActionResult> GetByAdmin(Guid adminId)
    {
        if (_currentUser.IsZoneAdmin && _currentUser.UserId != adminId)
            return Forbid();

        var zone = await _zoneService.GetByAdminIdAsync(adminId);
        return zone is null ? NotFound() : Ok(zone);
    }
}