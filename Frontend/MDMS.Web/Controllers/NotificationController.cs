using MDMS.Web.Localization;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MDMS.Web.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly IMdmsApiClient _apiClient;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public NotificationsController(IMdmsApiClient apiClient, IStringLocalizer<SharedResource> localizer)
    {
        _apiClient = apiClient;
        _localizer = localizer;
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
            TempData["ErrorMessage"] = result.ErrorMessage ?? _localizer["Could not mark notification as read."].Value;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var result = await _apiClient.PatchAsync<object>("api/Notifications/me/read-all");
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? _localizer["All unread notifications marked as read."].Value
            : (result.ErrorMessage ?? _localizer["Could not update notifications."].Value);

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
            ? _localizer["Notification preferences saved."].Value
            : (result.ErrorMessage ?? _localizer["Could not save preferences."].Value);

        return RedirectToAction(nameof(Index));
    }

    private sealed class UnreadCountDto
    {
        public int UnreadCount { get; set; }
    }
}