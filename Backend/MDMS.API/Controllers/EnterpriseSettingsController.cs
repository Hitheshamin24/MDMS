using MDMS.API.Extensions;
using MDMS.Application.DTOs.Settings;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "EnterpriseAdminOnly")]
[ApiController]
[Route("api/[controller]")]
public class EnterpriseSettingsController : ControllerBase
{
    private readonly IEnterpriseSettingsService _settingsService;
    private readonly ICurrentUserService _currentUser;

    public EnterpriseSettingsController(
        IEnterpriseSettingsService settingsService,
        ICurrentUserService currentUser)
    {
        _settingsService = settingsService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var settings = await _settingsService.GetAsync();

        if (settings is null)
            return NotFound();

        return Ok(settings);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateEnterpriseSettingsRequest request)
    {
        var result = await _settingsService.UpdateAsync(request, _currentUser.UserId);
        return this.ToActionResult(result);
    }
}