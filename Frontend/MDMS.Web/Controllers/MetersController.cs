
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

[Authorize]
public class MetersController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public MetersController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var meters = await _apiClient.GetAsync<List<MeterDto>>("api/Meters");

        return View(meters ?? new List<MeterDto>());
    }
}
