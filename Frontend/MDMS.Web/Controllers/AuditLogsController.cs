using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

[Authorize(Policy = "AdminAccess")]
public class AuditLogsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public AuditLogsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var auditLogs = await _apiClient
            .GetAsync<List<AuditLogDto>>("api/AuditLogs");

        return View(auditLogs ?? new List<AuditLogDto>());
    }
}