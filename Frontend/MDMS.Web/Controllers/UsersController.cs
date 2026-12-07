
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MDMS.Web.Models.DTOs;
using MDMS.Web.Services;

namespace MDMS.Web.Controllers;

[Authorize(Policy = "AdminAccess")]
public class UsersController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public UsersController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _apiClient.GetAsync<List<UserDto>>("api/Users");

        return View(users ?? new List<UserDto>());
    }
}
