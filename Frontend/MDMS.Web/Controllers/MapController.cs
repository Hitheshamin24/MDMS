using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize]
public class MapController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public MapController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index(Guid? zoneId = null)
    {
        var endpoint = zoneId.HasValue
            ? $"api/map/zones/{zoneId.Value}"
            : "api/map/overview";

        var model = await _apiClient.GetAsync<EnterpriseMapViewModel>(endpoint)
                    ?? new EnterpriseMapViewModel();

        return View(model);
    }
}
