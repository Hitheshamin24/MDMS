using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MeterReadingsController : ControllerBase
{
    private readonly IMeterReadingService readingService;
    public MeterReadingsController(IMeterReadingService readingService)
    {
        this.readingService = readingService;
    }
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var readings = await readingService.GetAllAsync();
        return Ok(readings);
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var reading = await readingService.GetByIdAsync(id);
        if (reading is null)
            return NotFound();
        return Ok(reading);
    }
    [HttpGet("meter/{meterId:guid}")]
    public async Task<IActionResult> GetByMeter(Guid meterId)
    {
        var readings = await readingService.GetByMeterIdAsync(meterId);
        return Ok(readings);
    }
    [HttpGet("meter/{meterId:guid}/date-range")]
    public async Task<IActionResult> GetByDateRange(
        Guid meterId,
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
    {
        if (startDate > endDate)
            return BadRequest("Start Date Cannot be later than end Date");

        var readings = await readingService.GetByMeterIdAndDateRangeAsync(meterId, startDate, endDate);
        return Ok(readings);
    }
    
}