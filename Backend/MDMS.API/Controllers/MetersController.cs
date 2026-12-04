using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MetersController : ControllerBase
{
    private readonly IMeterService meterService;
    public MetersController(IMeterService meterService)
    {
        this.meterService = meterService;
    }
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var meters = await meterService.GetAllAsync();
        return Ok(meters);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var meter = await meterService.GetByIdAsync(id);
        return meter is null ? NotFound() : Ok(meter);
    }
    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> GetByCustomer(Guid customerId)
    {
        var meters = await meterService.GetByCustomerIdAsync(customerId);
        return Ok(meters);
    }

    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetByZone(Guid zoneId)
    {
        var meters = await meterService.GetByZoneIdAsync(zoneId);
        return Ok(meters);
    }
}