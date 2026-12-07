using MDMS.API.Extensions;
using MDMS.Application.DTOs.Users;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ICurrentUserService _currentUser;

    public UsersController(
        IUserService userService,
        ICurrentUserService currentUser)
    {
        _userService = userService;
        _currentUser = currentUser;
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
        {
            var allUsers = await _userService.GetAllAsync();
            return Ok(allUsers);
        }

        if (_currentUser.ZoneId is not Guid zoneId)
            return Forbid();

        var zoneUsers = await _userService.GetByZoneIdAsync(zoneId);
        return Ok(zoneUsers);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged([FromQuery] UserQueryRequest query)
    {
        var scopeError = ApplyZoneAdminScope(query);
        if (scopeError is not null)
            return scopeError;

        return Ok(await _userService.GetPagedAsync(query));
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("customers/paged")]
    public async Task<IActionResult> GetCustomersPaged([FromQuery] UserQueryRequest query)
    {
        var scopeError = ApplyZoneAdminScope(query);
        if (scopeError is not null)
            return scopeError;

        query.Role = UserRole.Customer;
        return Ok(await _userService.GetPagedAsync(query));
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        if (_currentUser.UserId is not Guid userId)
            return Unauthorized();

        var user = await _userService.GetByIdAsync(userId);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (_currentUser.IsCustomer && _currentUser.UserId != id)
            return Forbid();

        var user = await _userService.GetByIdAsync(id);
        if (user is null)
            return NotFound();

        if (_currentUser.IsZoneAdmin &&
            (_currentUser.ZoneId is not Guid zoneId || user.ZoneId != zoneId))
        {
            return Forbid();
        }

        return Ok(user);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetByZone(Guid zoneId)
    {
        if (_currentUser.IsZoneAdmin && _currentUser.ZoneId != zoneId)
            return Forbid();

        var users = await _userService.GetByZoneIdAsync(zoneId);
        return Ok(users);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers()
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _userService.GetCustomersAsync());

        if (_currentUser.ZoneId is not Guid zoneId)
            return Forbid();

        return Ok(await _userService.GetCustomersByZoneIdAsync(zoneId));
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _userService.CreateAsync(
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
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _userService.UpdateAsync(
            id,
            request,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [HttpPut("me/profile")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request)
    {
        if (_currentUser.UserId is not Guid userId)
            return Unauthorized();

        var result = await _userService.UpdateProfileAsync(userId, request);
        return this.ToActionResult(result);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPatch("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _userService.SetStatusAsync(
            id,
            UserStatus.Inactive,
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

        var result = await _userService.SetStatusAsync(
            id,
            UserStatus.Active,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    private IActionResult? ApplyZoneAdminScope(UserQueryRequest query)
    {
        if (!_currentUser.IsZoneAdmin)
            return null;

        if (_currentUser.ZoneId is not Guid zoneId)
            return Forbid();

        if (query.ZoneId.HasValue && query.ZoneId.Value != zoneId)
            return Forbid();

        query.ZoneId = zoneId;
        return null;
    }
}
