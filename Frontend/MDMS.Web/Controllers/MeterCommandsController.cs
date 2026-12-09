using MDMS.Web.Localization;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MDMS.Web.Controllers;

[Authorize(Policy = "AdminAccess")]
public class MeterCommandsController : Controller
{
    private readonly IMdmsApiClient _apiClient;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public MeterCommandsController(IMdmsApiClient apiClient, IStringLocalizer<SharedResource> localizer)
    {
        _apiClient = apiClient;
        _localizer = localizer;
    }

    public async Task<IActionResult> Index(Guid? requestId = null)
    {
        var meters = await _apiClient.GetAsync<List<MeterDto>>("api/Meters")
                     ?? new List<MeterDto>();

        var requests = await _apiClient.GetAsync<List<BulkCommandRequestStatusDto>>("api/meter-commands")
                       ?? new List<BulkCommandRequestStatusDto>();

        var selectedId = requestId ?? requests.FirstOrDefault()?.RequestId;
        BulkCommandRequestStatusDto? selectedRequest = null;
        List<MeterCommandStatusDto> selectedCommands = new();

        if (selectedId is Guid id && id != Guid.Empty)
        {
            selectedRequest = await _apiClient.GetAsync<BulkCommandRequestStatusDto>($"api/meter-commands/{id}");
            if (selectedRequest is not null)
            {
                selectedCommands = await _apiClient.GetAsync<List<MeterCommandStatusDto>>($"api/meter-commands/{id}/commands")
                                   ?? new List<MeterCommandStatusDto>();
            }
        }

        var model = new BulkMeterCommandsViewModel
        {
            AvailableMeters = meters.OrderBy(m => m.MeterNumber).ToList(),
            RecentRequests = requests,
            SelectedRequest = selectedRequest,
            SelectedCommands = selectedCommands
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(List<Guid>? meterIds, int commandType)
    {
        if (meterIds is null || meterIds.Count == 0)
        {
            TempData["ErrorMessage"] = _localizer["Please select at least one meter before submitting a bulk command."].Value;
            return RedirectToAction(nameof(Index));
        }

        var result = await _apiClient.PostAsync<BulkMeterCommandResponseDto>(
            "api/meter-commands/bulk",
            new
            {
                MeterIds = meterIds,
                CommandType = commandType
            });

        if (!result.Succeeded || result.Data is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? _localizer["Failed to create bulk meter command."].Value;
            return RedirectToAction(nameof(Index));
        }

        TempData["StatusMessage"] = result.Data.Message;
        return RedirectToAction(nameof(Index), new { requestId = result.Data.RequestId });
    }

    [HttpGet]
    public async Task<IActionResult> StatusSnapshot(Guid requestId)
    {
        if (requestId == Guid.Empty)
            return BadRequest();

        var request = await _apiClient.GetAsync<BulkCommandRequestStatusDto>($"api/meter-commands/{requestId}");
        if (request is null)
            return NotFound();

        var commands = await _apiClient.GetAsync<List<MeterCommandStatusDto>>($"api/meter-commands/{requestId}/commands")
                       ?? new List<MeterCommandStatusDto>();

        return Json(new { request, commands });
    }
}
