using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AlertsController : ControllerBase
{
    private readonly IAlertService _alertService;

    public AlertsController(IAlertService alertService)
    {
        _alertService = alertService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var alerts = await _alertService.GetAllAsync();
        return Ok(alerts);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var alert = await _alertService.GetByIdAsync(id);

        if (alert is null)
            return NotFound();

        return Ok(alert);
    }

    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetByZone(Guid zoneId)
    {
        var alerts = await _alertService.GetByZoneIdAsync(zoneId);
        return Ok(alerts);
    }

    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> GetByCustomer(Guid customerId)
    {
        var alerts = await _alertService.GetByCustomerIdAsync(customerId);
        return Ok(alerts);
    }

    [HttpGet("status/{status}")]
    public async Task<IActionResult> GetByStatus(AlertStatus status)
    {
        var alerts = await _alertService.GetByStatusAsync(status);
        return Ok(alerts);
    }

    [HttpGet("severity/{severity}")]
    public async Task<IActionResult> GetBySeverity(AlertSeverity severity)
    {
        var alerts = await _alertService.GetBySeverityAsync(severity);
        return Ok(alerts);
    }
}