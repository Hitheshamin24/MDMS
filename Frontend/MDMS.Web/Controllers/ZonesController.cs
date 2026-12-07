
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

[Authorize]
public class ZonesController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public ZonesController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var zones = await _apiClient.GetAsync<List<ZoneDto>>("api/Zone");

        return View(zones ?? new List<ZoneDto>());
    }
}
