using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using MDMS.API.Controllers;
using MDMS.Application.DTOs.Auth;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Identity;
using MDMS.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace MDMS.Tests;

public class AuthenticationTests
{
    [Fact]
    public void JwtTokenService_GeneratesValidAccessToken_WithExpectedClaims()
    {
        var keyBytes = RandomNumberGenerator.GetBytes(64);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "MDMS.API",
                ["Jwt:Audience"] = "MDMS.Web",
                ["Jwt:SigningKey"] = Convert.ToBase64String(keyBytes),
                ["Jwt:AccessTokenExpirationMinutes"] = "15"
            })
            .Build();

        var service = new JwtTokenService(config);
        var zoneId = Guid.NewGuid();
        var user = new User
        {
            FullName = "Zone Admin 1",
            Email = "admin1@mdms.com",
            Role = UserRole.ZoneAdmin,
            ZoneId = zoneId
        };

        var tokenString = service.GenerateAccessToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

        Assert.Equal("MDMS.API", jwt.Issuer);
        Assert.Contains("MDMS.Web", jwt.Audiences);
        Assert.Equal(user.Id.ToString(), jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal(user.Email, jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("ZoneAdmin", jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
        Assert.Equal(zoneId.ToString(), jwt.Claims.First(c => c.Type == "zoneId").Value);
        Assert.InRange((jwt.ValidTo - DateTime.UtcNow).TotalMinutes, 13, 16);
    }

    [Fact]
    public async Task Login_SetsHttpOnlyCookie_AndReturnsOnlyLoginResponse()
    {
        var authService = new FakeAuthService
        {
            OnLogin = (_, _) => new AuthSessionResult
            {
                RefreshToken = "raw-refresh-token-1",
                LoginResponse = new LoginResponse
                {
                    AccessToken = "jwt-access-1",
                    ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                    UserId = Guid.NewGuid(),
                    FullName = "Admin",
                    Email = "admin1@mdms.com",
                    Role = "ZoneAdmin"
                }
            }
        };

        var controller = CreateAuthController(authService);

        var result = await controller.Login(new LoginRequest { Email = "admin1@mdms.com", Password = "Password@1" });

        var okResult = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<LoginResponse>(okResult.Value);
        Assert.Equal("jwt-access-1", payload.AccessToken);

        var setCookie = controller.Response.Headers.SetCookie.ToString();
        Assert.Contains("mdms_refresh_token=raw-refresh-token-1", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/auth", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_RotatesCookie_AndRejectsUntrustedOrigin()
    {
        var authService = new FakeAuthService
        {
            OnRefresh = (token, _) => token == "valid-token"
                ? new AuthSessionResult
                {
                    RefreshToken = "rotated-token-2",
                    LoginResponse = new LoginResponse { AccessToken = "jwt-access-2", Email = "admin1@mdms.com" }
                }
                : null
        };

        var controller = CreateAuthController(authService);
        controller.Request.Headers.Cookie = "mdms_refresh_token=valid-token";
        controller.Request.Headers.Origin = "http://localhost:5137";

        var ok = await controller.Refresh();
        Assert.IsType<OkObjectResult>(ok);
        Assert.Contains("mdms_refresh_token=rotated-token-2", controller.Response.Headers.SetCookie.ToString());

        // Untrusted browser Origin must be rejected (CSRF protection).
        var evilController = CreateAuthController(authService);
        evilController.Request.Headers.Cookie = "mdms_refresh_token=valid-token";
        evilController.Request.Headers.Origin = "https://evil.example.com";

        var forbidden = await evilController.Refresh();
        Assert.IsType<ForbidResult>(forbidden);
    }

    [Fact]
    public async Task Refresh_WithReusedOrInvalidToken_Returns401AndDeletesCookie()
    {
        var authService = new FakeAuthService { OnRefresh = (_, _) => null };
        var controller = CreateAuthController(authService);
        controller.Request.Headers.Cookie = "mdms_refresh_token=reused-token";

        var result = await controller.Refresh();

        Assert.IsType<UnauthorizedObjectResult>(result);
        var setCookie = controller.Response.Headers.SetCookie.ToString();
        Assert.Contains("mdms_refresh_token=;", setCookie);
    }

    [Fact]
    public async Task Logout_RevokesTokenAndClearsCookie()
    {
        var authService = new FakeAuthService();
        var controller = CreateAuthController(authService);
        controller.Request.Headers.Cookie = "mdms_refresh_token=active-session-token";

        var result = await controller.Logout();

        Assert.IsType<OkObjectResult>(result);
        Assert.Contains("active-session-token", authService.LoggedOutTokens);
        Assert.Contains("mdms_refresh_token=;", controller.Response.Headers.SetCookie.ToString());
    }

    private static AuthController CreateAuthController(FakeAuthService authService)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "http://localhost:5137"
            })
            .Build();

        var controller = new AuthController(authService, new FakeWebHostEnvironment(), config)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        controller.HttpContext.Request.Scheme = "http";
        controller.HttpContext.Request.Host = new HostString("localhost", 5054);
        return controller;
    }

    private sealed class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "MDMS.API";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
