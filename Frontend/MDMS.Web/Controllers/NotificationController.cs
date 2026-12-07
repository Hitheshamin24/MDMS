using MDMS.Web.Models.DTOs;
using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public NotificationsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var notifications = await _apiClient.GetAsync<List<NotificationDto>>("api/Notifications")
                            ?? new List<NotificationDto>();
        var unreadResponse = await _apiClient.GetAsync<UnreadCountDto>("api/Notifications/me/unread-count");
        var preferences = await _apiClient.GetAsync<NotificationPreferenceViewModel>("api/Notifications/me/preferences")
                          ?? new NotificationPreferenceViewModel();

        var model = new NotificationsViewModel
        {
            Notifications = notifications,
            UnreadCount = unreadResponse?.UnreadCount ?? notifications.Count(n => !n.IsRead),
            Preferences = preferences
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        var result = await _apiClient.PatchAsync<object>($"api/Notifications/{id}/read");
        if (!result.Succeeded)
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not mark notification as read.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var result = await _apiClient.PatchAsync<object>("api/Notifications/me/read-all");
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "All unread notifications marked as read."
            : (result.ErrorMessage ?? "Could not update notifications.");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePreferences(bool emailEnabled, bool smsEnabled)
    {
        var result = await _apiClient.PutAsync<object>(
            "api/Notifications/me/preferences",
            new { EmailEnabled = emailEnabled, SmsEnabled = smsEnabled });

        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Notification preferences saved."
            : (result.ErrorMessage ?? "Could not save preferences.");

        return RedirectToAction(nameof(Index));
    }

    private sealed class UnreadCountDto
    {
        public int UnreadCount { get; set; }
    }
}