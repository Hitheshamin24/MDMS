using MDMS.Web.Models.DTOs;
using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize]
public class BillsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public BillsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var bills = await _apiClient.GetAsync<List<BillDto>>("api/Bills")
                    ?? new List<BillDto>();

        var zones = User.IsInRole("EnterpriseAdmin")
            ? (await _apiClient.GetAsync<List<ZoneDto>>("api/Zone") ?? new List<ZoneDto>())
            : new List<ZoneDto>();

        var model = new BillsIndexViewModel
        {
            Bills = bills,
            Zones = zones.Where(z => z.IsActive).OrderBy(z => z.Name).ToList()
        };

        return View(model);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(int year, int month, Guid? zoneId)
    {
        var payload = new
        {
            Year = year,
            Month = month,
            ZoneId = User.IsInRole("EnterpriseAdmin") ? zoneId : null
        };

        var result = await _apiClient.PostAsync<GenerateBillsResponseDto>("api/billing/generate", payload);
        if (!result.Succeeded || result.Data is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not generate bills.";
            return RedirectToAction(nameof(Index));
        }

        TempData["StatusMessage"] = result.Data.Message;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayMock(
        Guid billId,
        int method,
        bool simulateSuccess,
        decimal? amount,
        string? failureReason)
    {
        var result = await _apiClient.PostAsync<PaymentDto>(
            $"api/bills/{billId}/payments/mock",
            new
            {
                Method = method,
                SimulateSuccess = simulateSuccess,
                Amount = amount,
                FailureReason = simulateSuccess ? null : failureReason
            });

        if (!result.Succeeded || result.Data is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Payment request failed.";
            return RedirectToAction(nameof(Index));
        }

        if (result.Data.Status == 1)
            TempData["StatusMessage"] = result.Data.Message;
        else
            TempData["ErrorMessage"] = result.Data.Message;

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Payments(Guid id)
    {
        var bill = await _apiClient.GetAsync<BillDto>($"api/Bills/{id}");
        if (bill is null)
        {
            TempData["ErrorMessage"] = "Bill not found.";
            return RedirectToAction(nameof(Index));
        }

        var payments = await _apiClient.GetAsync<List<PaymentDto>>($"api/bills/{id}/payments")
                       ?? new List<PaymentDto>();

        return View(new BillPaymentsViewModel
        {
            Bill = bill,
            Payments = payments
        });
    }

    public async Task<IActionResult> DownloadPdf(Guid id)
    {
        var file = await _apiClient.GetFileAsync($"api/reports/bill/{id}/pdf", $"bill-{id}.pdf");
        if (!file.Succeeded)
            return StatusCode((int)file.StatusCode, file.ErrorMessage ?? "Could not generate bill PDF.");

        return File(file.Bytes, file.ContentType, file.FileName);
    }
}
