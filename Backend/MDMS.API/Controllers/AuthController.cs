using MDMS.Application.DTOs.Auth;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string RefreshTokenCookieName = "mdms_refresh_token";
    private const int DefaultRefreshTokenSlidingDays = 7;

    private readonly IAuthService _authService;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    public AuthController(
        IAuthService authService,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        _authService = authService;
        _environment = environment;
        _configuration = configuration;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var session = await _authService.LoginAsync(request, GetClientIpAddress());

        if (session is null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password, or account is inactive."
            });
        }

        SetRefreshTokenCookie(session.RefreshToken);

        return Ok(session.LoginResponse);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        if (!Request.Cookies.TryGetValue(RefreshTokenCookieName, out var refreshToken) ||
            string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new
            {
                message = "Refresh token is missing."
            });
        }

        var session = await _authService.RefreshTokenAsync(refreshToken, GetClientIpAddress());

        if (session is null)
        {
            DeleteRefreshTokenCookie();
            return Unauthorized(new
            {
                message = "Invalid or expired refresh token."
            });
        }

        SetRefreshTokenCookie(session.RefreshToken);

        return Ok(session.LoginResponse);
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

    private void SetRefreshTokenCookie(string refreshToken)
    {
        var slidingDays = int.TryParse(
            _configuration["Jwt:RefreshTokenSlidingExpirationDays"],
            out var configuredDays) && configuredDays > 0
            ? configuredDays
            : DefaultRefreshTokenSlidingDays;

        var cookieOptions = CreateRefreshTokenCookieOptions(
            DateTimeOffset.UtcNow.AddDays(slidingDays));

        Response.Cookies.Append(RefreshTokenCookieName, refreshToken, cookieOptions);
    }

    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete(
            RefreshTokenCookieName,
            CreateRefreshTokenCookieOptions());
    }

    private CookieOptions CreateRefreshTokenCookieOptions(DateTimeOffset? expires = null)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps || !_environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            Expires = expires
        };
    }

    private string? GetClientIpAddress()
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrWhiteSpace(ip))
            return null;

        return ip.Length > 45 ? ip[..45] : ip;
    }
}
