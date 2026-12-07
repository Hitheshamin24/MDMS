using MDMS.API.Extensions;
using MDMS.Application.DTOs.Reports;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ICurrentUserService _currentUser;

    public ReportsController(
        IReportService reportService,
        ICurrentUserService currentUser)
    {
        _reportService = reportService;
        _currentUser = currentUser;
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetZoneConsumption(
        Guid zoneId,
        [FromQuery] ReportGranularity granularity = ReportGranularity.Month,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.GetZoneConsumptionReportAsync(
            zoneId, granularity, startDate, endDate, actorRole, _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("zone/{zoneId:guid}/export")]
    public async Task<IActionResult> ExportZoneConsumption(
        Guid zoneId,
        [FromQuery] ReportGranularity granularity = ReportGranularity.Month,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.ExportZoneConsumptionCsvAsync(
            zoneId, granularity, startDate, endDate, _currentUser.UserId, actorRole, _currentUser.ZoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return File(result.Data!, "text/csv", "zone-consumption-report.csv");
    }

    [HttpGet("meter/{meterId:guid}")]
    public async Task<IActionResult> GetMeterReport(
        Guid meterId,
        [FromQuery] ReportGranularity granularity = ReportGranularity.Month,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.GetMeterReportAsync(
            meterId, granularity, startDate, endDate, _currentUser.UserId, actorRole, _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [HttpGet("meter/{meterId:guid}/export")]
    public async Task<IActionResult> ExportMeterReport(
        Guid meterId,
        [FromQuery] ReportGranularity granularity = ReportGranularity.Month,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.ExportMeterReportCsvAsync(
            meterId, granularity, startDate, endDate, _currentUser.UserId, actorRole, _currentUser.ZoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return File(result.Data!, "text/csv", "meter-report.csv");
    }

    [Authorize(Policy = "EnterpriseAdminOnly")]
    [HttpGet("enterprise-comparison")]
    public async Task<IActionResult> GetEnterpriseComparison(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.GetEnterpriseComparisonAsync(
            startDate, endDate, actorRole);

        return this.ToActionResult(result);
    }

    [Authorize(Policy = "EnterpriseAdminOnly")]
    [HttpGet("enterprise-comparison/export")]
    public async Task<IActionResult> ExportEnterpriseComparison(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.ExportEnterpriseComparisonCsvAsync(
            startDate, endDate, _currentUser.UserId, actorRole);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return File(result.Data!, "text/csv", "enterprise-comparison.csv");
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("audit")]
    public async Task<IActionResult> GetAuditReport(
        [FromQuery] Guid? zoneId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.GetAuditReportAsync(
            zoneId, startDate, endDate, actorRole, _currentUser.ZoneId);

        return this.ToActionResult(result);
    }

    [Authorize(Policy = "AdminAccess")]
    [HttpGet("audit/export")]
    public async Task<IActionResult> ExportAuditReport(
        [FromQuery] Guid? zoneId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.ExportAuditReportCsvAsync(
            zoneId, startDate, endDate, _currentUser.UserId, actorRole, _currentUser.ZoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return File(result.Data!, "text/csv", "audit-report.csv");
    }

    [HttpGet("bill/{billId:guid}/pdf")]
    public async Task<IActionResult> DownloadBillPdf(Guid billId)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _reportService.GenerateBillPdfAsync(
            billId, _currentUser.UserId, actorRole, _currentUser.ZoneId);

        if (!result.Succeeded)
            return this.ToActionResult(result);

        return File(result.Data.PdfBytes, "application/pdf", result.Data.FileName);
    }
}
