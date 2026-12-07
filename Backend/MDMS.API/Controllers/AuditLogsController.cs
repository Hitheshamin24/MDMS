using MDMS.Application.DTOs.AuditLogs;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "AdminAccess")]
[ApiController]
[Route("api/[controller]")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;
    private readonly IUserService _userService;
    private readonly ICurrentUserService _currentUser;

    public AuditLogsController(
        IAuditLogService auditLogService,
        IUserService userService,
        ICurrentUserService currentUser)
    {
        _auditLogService = auditLogService;
        _userService = userService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _auditLogService.GetAllAsync());

        if (_currentUser.ZoneId is not Guid zoneId)
            return Forbid();

        return Ok(await _auditLogService.GetByZoneIdAsync(zoneId));
    }

    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged([FromQuery] AuditLogQueryRequest query)
    {
        if (query.StartDate.HasValue && query.EndDate.HasValue && query.StartDate > query.EndDate)
            return BadRequest("Start date cannot be later than end date.");

        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            if (query.ZoneId.HasValue && query.ZoneId.Value != zoneId)
                return Forbid();

            query.ZoneId = zoneId;
        }
        else if (!_currentUser.IsEnterpriseAdmin)
        {
            return Forbid();
        }

        return Ok(await _auditLogService.GetPagedAsync(query));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var log = await _auditLogService.GetByIdAsync(id);
        if (log is null)
            return NotFound();

        if (_currentUser.IsZoneAdmin)
        {
            if (log.UserId is not Guid logUserId)
                return Forbid();

            var user = await _userService.GetByIdAsync(logUserId);
            if (user is null || _currentUser.ZoneId is not Guid zoneId || user.ZoneId != zoneId)
                return Forbid();
        }

        return Ok(log);
    }

    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetByUser(Guid userId)
    {
        if (_currentUser.IsZoneAdmin)
        {
            var user = await _userService.GetByIdAsync(userId);
            if (user is null)
                return NotFound();

            if (_currentUser.ZoneId is not Guid zoneId || user.ZoneId != zoneId)
                return Forbid();
        }

        var logs = await _auditLogService.GetByUserIdAsync(userId);
        return Ok(logs);
    }

    [HttpGet("date-range")]
    public async Task<IActionResult> GetByDateRange(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
    {
        if (startDate > endDate)
            return BadRequest("Start date cannot be later than end date.");

        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _auditLogService.GetByDateRangeAsync(startDate, endDate));

        if (_currentUser.ZoneId is not Guid zoneId)
            return Forbid();

        var logs = await _auditLogService.GetByZoneIdAndDateRangeAsync(
            zoneId, startDate, endDate);

        return Ok(logs);
    }
}