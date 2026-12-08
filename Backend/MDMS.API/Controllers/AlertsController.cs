using MDMS.API.Extensions;
using MDMS.Application.DTOs.Alerts;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AlertsController : ControllerBase
{
    private readonly IAlertService _alertService;
    private readonly IUserService _userService;
    private readonly ICurrentUserService _currentUser;

    public AlertsController(
        IAlertService alertService,
        IUserService userService,
        ICurrentUserService currentUser)
    {
        _alertService = alertService;
        _userService = userService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _alertService.GetAllAsync());

        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            return Ok(await _alertService.GetByZoneIdAsync(zoneId));
        }

        if (_currentUser.IsCustomer && _currentUser.UserId is Guid customerId)
            return Ok(await _alertService.GetByCustomerIdAsync(customerId));

        return Forbid();
    }

    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged([FromQuery] AlertQueryRequest query)
    {
        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            if (query.ZoneId.HasValue && query.ZoneId.Value != zoneId)
                return Forbid();

            query.ZoneId = zoneId;
        }
        else if (_currentUser.IsCustomer)
        {
            if (_currentUser.UserId is not Guid customerId)
                return Forbid();

            if (query.CustomerId.HasValue && query.CustomerId.Value != customerId)
                return Forbid();

            if (query.ZoneId.HasValue && query.ZoneId.Value != _currentUser.ZoneId)
                return Forbid();

            query.CustomerId = customerId;
        }
        else if (!_currentUser.IsEnterpriseAdmin)
        {
            return Forbid();
        }

        return Ok(await _alertService.GetPagedAsync(query));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var alert = await _alertService.GetByIdAsync(id);
        if (alert is null)
            return NotFound();

        if (_currentUser.IsEnterpriseAdmin)
            return Ok(alert);

        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId || alert.ZoneId != zoneId)
                return Forbid();

            return Ok(alert);
        }

        if (_currentUser.IsCustomer && _currentUser.UserId == alert.CustomerId)
            return Ok(alert);

        return Forbid();
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetByZone(Guid zoneId)
    {
        if (_currentUser.IsZoneAdmin && _currentUser.ZoneId != zoneId)
            return Forbid();

        var alerts = await _alertService.GetByZoneIdAsync(zoneId);
        return Ok(alerts);
    }

    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> GetByCustomer(Guid customerId)
    {
        if (_currentUser.IsCustomer)
        {
            if (_currentUser.UserId != customerId)
                return Forbid();
        }
        else if (_currentUser.IsZoneAdmin)
        {
            var customer = await _userService.GetByIdAsync(customerId);
            if (customer is null)
                return NotFound();

            if (_currentUser.ZoneId is not Guid zoneId || customer.ZoneId != zoneId)
                return Forbid();
        }
        else if (!_currentUser.IsEnterpriseAdmin)
        {
            return Forbid();
        }

        var alerts = await _alertService.GetByCustomerIdAsync(customerId);
        return Ok(alerts);
    }

    [HttpGet("status/{status}")]
    public async Task<IActionResult> GetByStatus(AlertStatus status)
    {
        var alerts = await _alertService.GetByStatusAsync(status);
        return FilterAlertsForCurrentUser(alerts);
    }

    [HttpGet("severity/{severity}")]
    public async Task<IActionResult> GetBySeverity(AlertSeverity severity)
    {
        var alerts = await _alertService.GetBySeverityAsync(severity);
        return FilterAlertsForCurrentUser(alerts);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPost("evaluate")]
    public async Task<IActionResult> EvaluateHighConsumption([FromBody] EvaluateHighConsumptionRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _alertService.EvaluateMeterConsumptionAsync(
            request,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    private IActionResult FilterAlertsForCurrentUser(IEnumerable<AlertDto> alerts)
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(alerts);

        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            return Ok(alerts.Where(a => a.ZoneId == zoneId));
        }

        if (_currentUser.IsCustomer && _currentUser.UserId is Guid customerId)
            return Ok(alerts.Where(a => a.CustomerId == customerId));

        return Forbid();
    }
}