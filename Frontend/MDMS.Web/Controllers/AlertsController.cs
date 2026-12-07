using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

[Authorize]
public class AlertsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public AlertsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var alerts = await _apiClient
            .GetAsync<List<AlertDto>>("api/Alerts");

        return View(alerts ?? new List<AlertDto>());
    }
}