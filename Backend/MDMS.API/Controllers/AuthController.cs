
using MDMS.Application.DTOs.Auth;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var response = await _authService.LoginAsync(request);

        if (response is null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password, or account is inactive."
            });
        }

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("set-password")]
    public async Task<IActionResult> SetPassword(
        [FromBody] SetPasswordRequest request)
    {
        var result = await _authService.SetPasswordAsync(request);

        if (!result)
        {
            return BadRequest(new
            {
                message = "Password setup failed. The token may be invalid or expired, or the account may already have a password."
            });
        }

        return Ok(new
        {
            message = "Password set successfully. You can now log in."
        });
    }

}
