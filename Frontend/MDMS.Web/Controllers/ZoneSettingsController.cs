using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

[Authorize(Policy = "AdminAccess")]
public class ZoneSettingsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public ZoneSettingsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var settings = await _apiClient
            .GetAsync<List<ZoneSettingDto>>("api/ZoneSettings");

        return View(settings ?? new List<ZoneSettingDto>());
    }
}