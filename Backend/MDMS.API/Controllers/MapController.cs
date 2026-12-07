using MDMS.API.Extensions;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class MapController : ControllerBase
{
    private readonly IMapService _mapService;
    private readonly ICurrentUserService _currentUser;

    public MapController(
        IMapService mapService,
        ICurrentUserService currentUser)
    {
        _mapService = mapService;
        _currentUser = currentUser;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _mapService.GetMapOverviewAsync(
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [HttpGet("zones/{zoneId:guid}")]
    public async Task<IActionResult> GetZoneDetails(Guid zoneId)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _mapService.GetZoneMapDetailsAsync(
            zoneId,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }
}
