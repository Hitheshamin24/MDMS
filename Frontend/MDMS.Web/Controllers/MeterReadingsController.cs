using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

[Authorize]
public class MeterReadingsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public MeterReadingsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var readings = await _apiClient
            .GetAsync<List<MeterReadingDto>>("api/MeterReadings");

        return View(readings ?? new List<MeterReadingDto>());
    }
}