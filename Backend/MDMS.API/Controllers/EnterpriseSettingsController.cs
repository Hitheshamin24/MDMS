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

    public EnterpriseSettingsController(
        IEnterpriseSettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var settings = await _settingsService.GetAsync();

        if (settings is null)
            return NotFound();

        return Ok(settings);
    }
}