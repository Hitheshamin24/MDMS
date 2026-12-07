using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class MeterReadingsController : ControllerBase
{
    private readonly IMeterReadingService _readingService;
    private readonly IMeterService _meterService;
    private readonly ICurrentUserService _currentUser;

    public MeterReadingsController(
        IMeterReadingService readingService,
        IMeterService meterService,
        ICurrentUserService currentUser)
    {
        _readingService = readingService;
        _meterService = meterService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _readingService.GetAllAsync());

        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            return Ok(await _readingService.GetByZoneIdAsync(zoneId));
        }

        if (_currentUser.UserId is not Guid customerId)
            return Forbid();

        return Ok(await _readingService.GetByCustomerIdAsync(customerId));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var reading = await _readingService.GetByIdAsync(id);
        if (reading is null)
            return NotFound();

        var authError = await AuthorizeMeterAccessAsync(reading.MeterId);
        if (authError is not null)
            return authError;

        return Ok(reading);
    }

    [HttpGet("meter/{meterId:guid}")]
    public async Task<IActionResult> GetByMeter(Guid meterId)
    {
        var authError = await AuthorizeMeterAccessAsync(meterId);
        if (authError is not null)
            return authError;

        var readings = await _readingService.GetByMeterIdAsync(meterId);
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

        var authError = await AuthorizeMeterAccessAsync(meterId);
        if (authError is not null)
            return authError;

        var readings = await _readingService.GetByMeterIdAndDateRangeAsync(meterId, startDate, endDate);
        return Ok(readings);
    }

    private async Task<IActionResult?> AuthorizeMeterAccessAsync(Guid meterId)
    {
        if (_currentUser.IsEnterpriseAdmin)
            return null;

        var meter = await _meterService.GetByIdAsync(meterId);
        if (meter is null)
            return NotFound();

        if (_currentUser.IsZoneAdmin)
        {
            return _currentUser.ZoneId is Guid zoneId && meter.ZoneId == zoneId
                ? null
                : Forbid();
        }

        if (_currentUser.IsCustomer)
        {
            return _currentUser.UserId == meter.CustomerId
                ? null
                : Forbid();
        }

        return Forbid();
    }
}