using MDMS.API.Extensions;
using MDMS.Application.DTOs.Bills;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "AdminAccess")]
[ApiController]
[Route("api/billing")]
public class BillingController : ControllerBase
{
    private readonly IBillService _billService;
    private readonly ICurrentUserService _currentUser;

    public BillingController(
        IBillService billService,
        ICurrentUserService currentUser)
    {
        _billService = billService;
        _currentUser = currentUser;
    }

    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromBody] GenerateBillRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _billService.GenerateBillsAsync(
            request,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }
}
