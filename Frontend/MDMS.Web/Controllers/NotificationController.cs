using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

public class NotificationsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public NotificationsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var notifications = await _apiClient
            .GetAsync<List<NotificationDto>>("api/Notifications");

        return View(notifications ?? new List<NotificationDto>());
    }
}