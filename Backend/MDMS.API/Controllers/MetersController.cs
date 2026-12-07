using MDMS.API.Extensions;
using MDMS.Application.DTOs.Meters;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class MetersController : ControllerBase
{
    private readonly IMeterService _meterService;
    private readonly IUserService _userService;
    private readonly ICurrentUserService _currentUser;

    public MetersController(
        IMeterService meterService,
        IUserService userService,
        ICurrentUserService currentUser)
    {
        _meterService = meterService;
        _userService = userService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _meterService.GetAllAsync());

        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            return Ok(await _meterService.GetByZoneIdAsync(zoneId));
        }

        if (_currentUser.UserId is not Guid customerId)
            return Forbid();

        return Ok(await _meterService.GetByCustomerIdAsync(customerId));
    }

    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged([FromQuery] MeterQueryRequest query)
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

        return Ok(await _meterService.GetPagedAsync(query));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var meter = await _meterService.GetByIdAsync(id);
        if (meter is null)
            return NotFound();

        if (_currentUser.IsZoneAdmin &&
            (_currentUser.ZoneId is not Guid zoneId || meter.ZoneId != zoneId))
        {
            return Forbid();
        }

        if (_currentUser.IsCustomer && _currentUser.UserId != meter.CustomerId)
            return Forbid();

        return Ok(meter);
    }

    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> GetByCustomer(Guid customerId)
    {
        if (_currentUser.IsCustomer && _currentUser.UserId != customerId)
            return Forbid();

        if (_currentUser.IsZoneAdmin)
        {
            var customer = await _userService.GetByIdAsync(customerId);
            if (customer is null)
                return NotFound();

            if (_currentUser.ZoneId is not Guid zoneId || customer.ZoneId != zoneId)
                return Forbid();
        }

        var meters = await _meterService.GetByCustomerIdAsync(customerId);
        return Ok(meters);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetByZone(Guid zoneId)
    {
        if (_currentUser.IsZoneAdmin && _currentUser.ZoneId != zoneId)
            return Forbid();

        var meters = await _meterService.GetByZoneIdAsync(zoneId);
        return Ok(meters);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMeterRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _meterService.CreateAsync(
            request,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMeterRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _meterService.UpdateAsync(
            id,
            request,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPatch("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _meterService.SetStatusAsync(
            id,
            MeterStatus.Inactive,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPatch("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _meterService.SetStatusAsync(
            id,
            MeterStatus.Active,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }
}