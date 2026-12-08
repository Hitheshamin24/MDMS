using MDMS.API.Extensions;
using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "AdminAccess")]
[ApiController]
[Route("api/meter-commands")]
public class MeterCommandsController : ControllerBase
{
    private readonly IBulkMeterCommandService _bulkMeterCommandService;
    private readonly ICurrentUserService _currentUser;

    public MeterCommandsController(
        IBulkMeterCommandService bulkMeterCommandService,
        ICurrentUserService currentUser)
    {
        _bulkMeterCommandService = bulkMeterCommandService;
        _currentUser = currentUser;
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> CreateBulkCommand([FromBody] BulkMeterCommandRequestDto request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _bulkMeterCommandService.CreateBulkCommandAsync(
            request,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return CreatedAtAction(
            nameof(GetRequestStatus),
            new { requestId = result.Data!.RequestId },
            result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> GetRequests()
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _bulkMeterCommandService.GetRequestsAsync(
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [HttpGet("{requestId:guid}")]
    public async Task<IActionResult> GetRequestStatus(Guid requestId)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _bulkMeterCommandService.GetRequestStatusAsync(
            requestId,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [HttpGet("{requestId:guid}/commands")]
    public async Task<IActionResult> GetRequestCommands(Guid requestId)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _bulkMeterCommandService.GetRequestCommandsAsync(
            requestId,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }
}
