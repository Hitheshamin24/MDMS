using MDMS.API.Extensions;
using MDMS.Application.Common;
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

    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged([FromQuery] ZoneQueryRequest query)
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _zoneService.GetPagedAsync(query));

        if (_currentUser.ZoneId is not Guid zoneId)
        {
            return Ok(PagedResult<ZoneDto>.Create(
                Array.Empty<ZoneDto>(),
                0,
                query.NormalizedPage,
                query.NormalizedPageSize));
        }

        return Ok(await _zoneService.GetPagedAsync(query, zoneId));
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

    [Authorize(Policy = "EnterpriseAdminOnly")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateZoneRequest request)
    {
        var result = await _zoneService.CreateAsync(request, _currentUser.UserId);
        if (!result.Succeeded)
            return this.ToActionResult(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [Authorize(Policy = "EnterpriseAdminOnly")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateZoneRequest request)
    {
        var result = await _zoneService.UpdateAsync(id, request, _currentUser.UserId);
        return this.ToActionResult(result);
    }

    [Authorize(Policy = "EnterpriseAdminOnly")]
    [HttpPatch("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        var result = await _zoneService.SetActiveStatusAsync(id, isActive: false, _currentUser.UserId);
        return this.ToActionResult(result);
    }

    [Authorize(Policy = "EnterpriseAdminOnly")]
    [HttpPatch("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id)
    {
        var result = await _zoneService.SetActiveStatusAsync(id, isActive: true, _currentUser.UserId);
        return this.ToActionResult(result);
    }
}