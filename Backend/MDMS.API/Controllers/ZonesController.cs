using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ZoneController : ControllerBase
{
    private readonly IZoneService zoneService;
    public ZoneController(IZoneService zoneService)
    {
        this.zoneService = zoneService;
    }
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var zones = await zoneService.GetAllAsync();
        return Ok(zones);
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var zone = await zoneService.GetByIdAsync(id);
        if (zone is null)
        {
            return NotFound();
        }
        return Ok(zone);
    }

    [HttpGet("admin/{adminId:guid}")]
    public async Task<IActionResult> GetByAdmin(Guid adminId)
    {
        var zone = await zoneService.GetByAdminIdAsync(adminId);
        return zone is null ? NotFound() : Ok(zone);
    }
}