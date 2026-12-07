using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

[Authorize(Policy = "EnterpriseAdminOnly")]
public class SettingsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public SettingsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var settings = await _apiClient
            .GetAsync<EnterpriseSettingDto>("api/EnterpriseSettings");

        return View(settings);
    }
}