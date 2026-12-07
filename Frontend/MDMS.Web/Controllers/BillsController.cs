using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize]
public class BillsController : Controller
{
    private readonly IMdmsApiClient apiClient;
    public BillsController(IMdmsApiClient apiClient)
    {
        this.apiClient=apiClient;
    }
     public async Task<IActionResult> Index()
    {
        var bills = await apiClient.GetAsync<List<BillDto>>("api/Bills");

        return View(bills ?? new List<BillDto>());
    }
}