using System.Security.Cryptography;
using System.Text;
using MDMS.Application.DTOs.Auth;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace MDMS.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private const int DefaultAccessTokenExpirationMinutes = 15;
    private const int DefaultRefreshTokenSlidingDays = 7;
    private const int DefaultRefreshTokenAbsoluteDays = 30;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IConfiguration _configuration;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IJwtTokenService jwtTokenService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _jwtTokenService = jwtTokenService;
        _configuration = configuration;
    }

    public async Task<AuthSessionResult?> LoginAsync(LoginRequest request)
    {
        var identityUser = await _userManager.FindByEmailAsync(request.Email);

        if (identityUser is null)
            return null;

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == identityUser.DomainUserId);

        if (domainUser is null || domainUser.Status != UserStatus.Active)
            return null;

        var result = await _signInManager.CheckPasswordSignInAsync(
            identityUser,
            request.Password,
            lockoutOnFailure: true
        );

        if (!result.Succeeded)
            return null;

        var now = DateTime.UtcNow;
        var accessToken = _jwtTokenService.GenerateAccessToken(domainUser);
        var expirationMinutes = GetConfigInt("Jwt:AccessTokenExpirationMinutes", DefaultAccessTokenExpirationMinutes);
        var slidingDays = GetConfigInt("Jwt:RefreshTokenSlidingExpirationDays", DefaultRefreshTokenSlidingDays);
        var absoluteDays = GetConfigInt("Jwt:RefreshTokenAbsoluteExpirationDays", DefaultRefreshTokenAbsoluteDays);

        var rawRefreshToken = GenerateSecureRefreshToken();
        var refreshTokenHash = ComputeSha256Hash(rawRefreshToken);

        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = identityUser.Id,
            TokenHash = refreshTokenHash,
            TokenFamilyId = Guid.NewGuid(),
            CreatedAt = now,
            ExpiresAt = now.AddDays(slidingDays),
            AbsoluteExpiresAt = now.AddDays(absoluteDays)
        };

        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        return new AuthSessionResult
        {
            LoginResponse = new LoginResponse
            {
                AccessToken = accessToken,
                ExpiresAt = now.AddMinutes(expirationMinutes),
                UserId = domainUser.Id,
                FullName = domainUser.FullName,
                Email = domainUser.Email,
                Role = domainUser.Role.ToString(),
                ZoneId = domainUser.ZoneId
            },
            RefreshToken = rawRefreshToken
        };
    }

    public async Task<string?> GeneratePasswordSetupTokenAsync(Guid userId)
    {
        var identityUser = await _userManager.Users
            .FirstOrDefaultAsync(u => u.DomainUserId == userId);

        if (identityUser == null)
            return null;

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (domainUser == null ||
            domainUser.Status != UserStatus.Active)
            return null;

        return await _userManager.GeneratePasswordResetTokenAsync(
            identityUser
        );
    }

    public async Task<bool> SetPasswordAsync(SetPasswordRequest request)
    {
        var identityUser = await _userManager.FindByEmailAsync(
            request.Email
        );

        if (identityUser == null)
            return false;

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == identityUser.DomainUserId);

        if (domainUser == null ||
            domainUser.Status != UserStatus.Active)
            return false;

        // SetPasswordAsync is intended for users without a password.
        // Reject requests if a password has already been configured.
        if (await _userManager.HasPasswordAsync(identityUser))
            return false;

        var result = await _userManager.ResetPasswordAsync(
            identityUser,
            request.Token,
            request.NewPassword
        );

        return result.Succeeded;
    }

    private int GetConfigInt(string key, int defaultValue)
    {
        return int.TryParse(_configuration[key], out var value) && value > 0
            ? value
            : defaultValue;
    }

    private static string GenerateSecureRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');
    }

    private static string ComputeSha256Hash(string rawToken)
    {
        var bytes = Encoding.UTF8.GetBytes(rawToken);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
