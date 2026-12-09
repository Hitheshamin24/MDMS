using MDMS.Web.Localization;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MDMS.Web.Controllers;

[Authorize]
public class AlertsController : Controller
{
    private readonly IMdmsApiClient _apiClient;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public AlertsController(IMdmsApiClient apiClient, IStringLocalizer<SharedResource> localizer)
    {
        _apiClient = apiClient;
        _localizer = localizer;
    }

    public async Task<IActionResult> Index()
    {
        var alerts = await _apiClient.GetAsync<List<AlertDto>>("api/Alerts")
                     ?? new List<AlertDto>();

        var isAdmin = User.IsInRole("EnterpriseAdmin") || User.IsInRole("ZoneAdmin");
        var meters = isAdmin
            ? (await _apiClient.GetAsync<List<MeterDto>>("api/Meters") ?? new List<MeterDto>())
            : new List<MeterDto>();

        return View(new AlertsIndexViewModel
        {
            Alerts = alerts,
            Meters = meters.OrderBy(m => m.MeterNumber).ToList()
        });
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Evaluate(Guid meterId, decimal consumption)
    {
        var result = await _apiClient.PostAsync<HighConsumptionEvaluationDto>(
            "api/alerts/evaluate",
            new { MeterId = meterId, Consumption = consumption });

        if (!result.Succeeded || result.Data is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? _localizer["Could not evaluate meter consumption."].Value;
            return RedirectToAction(nameof(Index));
        }

        TempData["StatusMessage"] = result.Data.Message;
        return RedirectToAction(nameof(Index));
    }
}
