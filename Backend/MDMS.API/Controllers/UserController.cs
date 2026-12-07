using MDMS.Application.Interfaces;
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
}
