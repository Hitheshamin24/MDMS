using MDMS.Web.Models.DTOs;
using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IMdmsApiClient apiClient;
    public HomeController(IMdmsApiClient apiClient)
    {
        this.apiClient = apiClient;
    }
    public async Task<IActionResult> Index()
    {
        var isAdmin = User.IsInRole("EnterpriseAdmin") || User.IsInRole("ZoneAdmin");
        var users = isAdmin
            ? await apiClient.GetAsync<List<UserDto>>("api/Users")
            : new List<UserDto>();
        var meters = await apiClient.GetAsync<List<MeterDto>>("api/Meters");
        var zones = await apiClient.GetAsync<List<ZoneDto>>("api/Zone");
        var bills = await apiClient.GetAsync<List<BillDto>>("api/Bills");
        var model = new DashboardViewModel
        {
            TotalUsers = users?.Count ?? 0,
            TotalMeters = meters?.Count ?? 0,
            TotalZones = zones?.Count ?? 0,
            TotalBills=bills?.Count ?? 0,
            TotalBillAmount=bills?.Sum(b=>b.Amount)??0,
            Users = users ?? new List<UserDto>(),
            Meters = meters ?? new List<MeterDto>(),
            Zones = zones ?? new List<ZoneDto>(),
            Bills = bills ?? new List<BillDto>()
        };
        return View(model);
    }
}