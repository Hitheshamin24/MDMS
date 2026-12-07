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
        if (!IsTrustedRequestOrigin())
        {
            return Forbid();
        }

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
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        if (!IsTrustedRequestOrigin())
        {
            return Forbid();
        }

        if (Request.Cookies.TryGetValue(RefreshTokenCookieName, out var refreshToken) &&
            !string.IsNullOrWhiteSpace(refreshToken))
        {
            await _authService.LogoutAsync(refreshToken);
        }

        DeleteRefreshTokenCookie();

        return Ok(new
        {
            message = "Logged out successfully."
        });
    }

    [AllowAnonymous]
    [HttpPost("request-password-setup")]
    public async Task<IActionResult> RequestPasswordSetup(
        [FromBody] RequestPasswordSetupRequest request)
    {
        await _authService.RequestPasswordSetupAsync(request.Email);

        return Ok(new
        {
            message = "If an active account without a password matches that email, a password setup link has been sent."
        });
    }

    [Authorize(Roles = "EnterpriseAdmin")]
    [HttpPost("send-password-setup/{userId:guid}")]
    public async Task<IActionResult> SendPasswordSetup(Guid userId)
    {
        var sent = await _authService.SendPasswordSetupEmailAsync(userId);

        if (!sent)
        {
            return BadRequest(new
            {
                message = "Unable to send password setup email. The user may not exist, may be inactive, or may already have a password."
            });
        }

        return Ok(new
        {
            message = "Password setup email sent successfully."
        });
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

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request)
    {
        await _authService.ForgotPasswordAsync(request.Email);

        return Ok(new
        {
            message = "If an active account matches that email, password reset instructions have been sent."
        });
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request)
    {
        var result = await _authService.ResetPasswordAsync(request);

        if (!result)
        {
            return BadRequest(new
            {
                message = "Password reset failed. The token may be invalid or expired, or the password does not meet requirements."
            });
        }

        DeleteRefreshTokenCookie();

        return Ok(new
        {
            message = "Password reset successfully. Please log in with your new password."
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

    private bool IsTrustedRequestOrigin()
    {
        var candidate = Request.Headers.Origin.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(candidate))
            candidate = Request.Headers.Referer.FirstOrDefault();

        if (string.IsNullOrWhiteSpace(candidate))
            return true;

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var requestOriginUri))
            return false;

        var requestAuthority = requestOriginUri.GetLeftPart(UriPartial.Authority);
        var selfAuthority = $"{Request.Scheme}://{Request.Host}";
        if (string.Equals(requestAuthority, selfAuthority, StringComparison.OrdinalIgnoreCase))
            return true;

        var allowedOrigins = _configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>()
            ?? [_configuration["Frontend:BaseUrl"] ?? "http://localhost:5137"];

        return allowedOrigins.Any(origin =>
            Uri.TryCreate(origin, UriKind.Absolute, out var allowedUri) &&
            string.Equals(
                requestAuthority,
                allowedUri.GetLeftPart(UriPartial.Authority),
                StringComparison.OrdinalIgnoreCase));
    }

    private string? GetClientIpAddress()
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrWhiteSpace(ip))
            return null;

        return ip.Length > 45 ? ip[..45] : ip;
    }
}
