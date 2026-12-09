using System.Globalization;
using MDMS.Web.Localization;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Models.ViewModels;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MDMS.Web.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly IMdmsApiClient _apiClient;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public ReportsController(IMdmsApiClient apiClient, IStringLocalizer<SharedResource> localizer)
    {
        _apiClient = apiClient;
        _localizer = localizer;
    }

    public async Task<IActionResult> Index(
        Guid? zoneId = null,
        Guid? meterId = null,
        string granularity = "Month",
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var isEnterpriseAdmin = User.IsInRole("EnterpriseAdmin");
        var isZoneAdmin = User.IsInRole("ZoneAdmin");
        var isAdmin = isEnterpriseAdmin || isZoneAdmin;

        var zones = await _apiClient.GetAsync<List<ZoneDto>>("api/Zone") ?? new List<ZoneDto>();
        var meters = await _apiClient.GetAsync<List<MeterDto>>("api/Meters") ?? new List<MeterDto>();

        var selectedZoneId = zoneId ?? zones.FirstOrDefault()?.Id;
        var selectedMeterId = meterId ?? meters.FirstOrDefault()?.Id;
        var safeGranularity = NormalizeGranularity(granularity);
        var dateQuery = BuildDateQuery(startDate, endDate);

        var model = new ReportsDashboardViewModel
        {
            Granularity = safeGranularity,
            StartDate = startDate,
            EndDate = endDate,
            SelectedZoneId = selectedZoneId,
            SelectedMeterId = selectedMeterId,
            Zones = zones,
            Meters = meters
        };

        if (isAdmin && selectedZoneId.HasValue)
        {
            model.ZoneReport = await _apiClient.GetAsync<ZoneConsumptionReportViewModel>(
                $"api/reports/zone/{selectedZoneId.Value}?granularity={safeGranularity}{dateQuery}");

            var auditZoneParam = isZoneAdmin ? string.Empty : $"&zoneId={selectedZoneId.Value}";
            model.AuditSummary = await _apiClient.GetAsync<AuditReportSummaryViewModel>(
                $"api/reports/audit?_{auditZoneParam}{dateQuery}".Replace("?&", "?"));
        }

        if (selectedMeterId.HasValue)
        {
            model.MeterReport = await _apiClient.GetAsync<MeterReportViewModel>(
                $"api/reports/meter/{selectedMeterId.Value}?granularity={safeGranularity}{dateQuery}");
        }

        if (isEnterpriseAdmin)
        {
            var comparisonQuery = dateQuery.TrimStart('&');
            var endpoint = string.IsNullOrEmpty(comparisonQuery)
                ? "api/reports/enterprise-comparison"
                : $"api/reports/enterprise-comparison?{comparisonQuery}";

            model.EnterpriseComparison = await _apiClient.GetAsync<EnterpriseComparisonReportViewModel>(endpoint);
        }

        return View(model);
    }

    [Authorize(Policy = "AdminAccess")]
    public Task<IActionResult> ExportZoneCsv(
        Guid zoneId,
        string granularity = "Month",
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var safeGranularity = NormalizeGranularity(granularity);
        var dateQuery = BuildDateQuery(startDate, endDate);
        return DownloadCsvAsync(
            $"api/reports/zone/{zoneId}/export?granularity={safeGranularity}{dateQuery}",
            "zone-consumption-report.csv");
    }

    public Task<IActionResult> ExportMeterCsv(
        Guid meterId,
        string granularity = "Month",
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var safeGranularity = NormalizeGranularity(granularity);
        var dateQuery = BuildDateQuery(startDate, endDate);
        return DownloadCsvAsync(
            $"api/reports/meter/{meterId}/export?granularity={safeGranularity}{dateQuery}",
            "meter-report.csv");
    }

    [Authorize(Policy = "EnterpriseAdminOnly")]
    public Task<IActionResult> ExportEnterpriseCsv(
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var dateQuery = BuildDateQuery(startDate, endDate).TrimStart('&');
        var endpoint = string.IsNullOrEmpty(dateQuery)
            ? "api/reports/enterprise-comparison/export"
            : $"api/reports/enterprise-comparison/export?{dateQuery}";

        return DownloadCsvAsync(endpoint, "enterprise-comparison.csv");
    }

    [Authorize(Policy = "AdminAccess")]
    public Task<IActionResult> ExportAuditCsv(
        Guid? zoneId = null,
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var queryParts = new List<string>();
        if (zoneId.HasValue && User.IsInRole("EnterpriseAdmin"))
            queryParts.Add($"zoneId={zoneId.Value}");
        if (startDate.HasValue)
            queryParts.Add($"startDate={Uri.EscapeDataString(startDate.Value.ToString("O", CultureInfo.InvariantCulture))}");
        if (endDate.HasValue)
            queryParts.Add($"endDate={Uri.EscapeDataString(endDate.Value.ToString("O", CultureInfo.InvariantCulture))}");

        var endpoint = queryParts.Count == 0
            ? "api/reports/audit/export"
            : $"api/reports/audit/export?{string.Join("&", queryParts)}";

        return DownloadCsvAsync(endpoint, "audit-report.csv");
    }

    private async Task<IActionResult> DownloadCsvAsync(string endpoint, string defaultFileName)
    {
        var file = await _apiClient.GetFileAsync(endpoint, defaultFileName);
        if (!file.Succeeded)
            return StatusCode((int)file.StatusCode, file.ErrorMessage ?? _localizer["Export failed."].Value);

        return File(file.Bytes, file.ContentType, file.FileName);
    }

    private static string NormalizeGranularity(string granularity)
    {
        return granularity switch
        {
            "Day" or "Week" or "Month" or "Year" => granularity,
            _ => "Month"
        };
    }

    private static string BuildDateQuery(DateTime? startDate, DateTime? endDate)
    {
        var parts = string.Empty;
        if (startDate.HasValue)
            parts += $"&startDate={Uri.EscapeDataString(startDate.Value.ToString("O", CultureInfo.InvariantCulture))}";
        if (endDate.HasValue)
            parts += $"&endDate={Uri.EscapeDataString(endDate.Value.ToString("O", CultureInfo.InvariantCulture))}";
        return parts;
    }
}
