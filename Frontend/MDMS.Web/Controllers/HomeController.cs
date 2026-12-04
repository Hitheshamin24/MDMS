using MDMS.Web.Models.DTOs;
using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public class HomeController : Controller
{
    private readonly IMdmsApiClient apiClient;
    public HomeController(IMdmsApiClient apiClient)
    {
        this.apiClient = apiClient;
    }
    public async Task<IActionResult> Index()
    {
        var users = await apiClient.GetAsync<List<UserDto>>("api/Users");
        var meters = await apiClient.GetAsync<List<MeterDto>>("api/Meters");
        var model = new DashboardViewModel
        {
            TotalUsers = users?.Count ?? 0,
            TotalMeters = meters?.Count ?? 0,
            Users = users ?? new List<UserDto>(),
            Meters = meters ?? new List<MeterDto>()
        };
        return View(model);
    }
}