using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ZoneSettingsController : ControllerBase
{
    private readonly IZoneSettingsService _zoneSettingsService;

    public ZoneSettingsController(IZoneSettingsService zoneSettingsService)
    {
        _zoneSettingsService = zoneSettingsService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var settings = await _zoneSettingsService.GetAllAsync();
        return Ok(settings);
    }

    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetByZone(Guid zoneId)
    {
        var settings =
            await _zoneSettingsService.GetByZoneIdAsync(zoneId);

        if (settings is null)
            return NotFound();

        return Ok(settings);
    }
}