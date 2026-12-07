using System.Net;
using System.Security.Cryptography;
using System.Text;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Auth;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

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
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IJwtTokenService jwtTokenService,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _jwtTokenService = jwtTokenService;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<AuthSessionResult?> LoginAsync(LoginRequest request, string? ipAddress = null)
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
            AbsoluteExpiresAt = now.AddDays(absoluteDays),
            CreatedByIp = ipAddress
        };

        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        return BuildAuthSessionResult(domainUser, rawRefreshToken, now);
    }

    public async Task<AuthSessionResult?> RefreshTokenAsync(string refreshToken, string? ipAddress = null)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        var tokenHash = ComputeSha256Hash(refreshToken);
        var existingToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

        if (existingToken is null)
            return null;

        var now = DateTime.UtcNow;

        // Reuse detection: if an already-revoked token is presented, revoke the entire session family.
        if (existingToken.RevokedAt is not null)
        {
            await RevokeTokenFamilyAsync(existingToken.TokenFamilyId, now);
            return null;
        }

        if (existingToken.ExpiresAt <= now || existingToken.AbsoluteExpiresAt <= now)
        {
            existingToken.RevokedAt = now;
            await _context.SaveChangesAsync();
            return null;
        }

        var identityUser = await _userManager.FindByIdAsync(existingToken.UserId.ToString());
        if (identityUser is null || await _userManager.IsLockedOutAsync(identityUser))
        {
            await RevokeTokenFamilyAsync(existingToken.TokenFamilyId, now);
            return null;
        }

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == identityUser.DomainUserId);

        if (domainUser is null || domainUser.Status != UserStatus.Active)
        {
            await RevokeTokenFamilyAsync(existingToken.TokenFamilyId, now);
            return null;
        }

        var slidingDays = GetConfigInt("Jwt:RefreshTokenSlidingExpirationDays", DefaultRefreshTokenSlidingDays);
        var slidingExpiry = now.AddDays(slidingDays);
        var nextExpiresAt = slidingExpiry <= existingToken.AbsoluteExpiresAt
            ? slidingExpiry
            : existingToken.AbsoluteExpiresAt;

        var newRawRefreshToken = GenerateSecureRefreshToken();
        var newTokenHash = ComputeSha256Hash(newRawRefreshToken);

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Atomically mark the current token as revoked only if it is still unrevoked.
        var updatedRows = await _context.RefreshTokens
            .Where(rt => rt.Id == existingToken.Id && rt.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.RevokedAt, now)
                .SetProperty(rt => rt.ReplacedByTokenHash, newTokenHash));

        if (updatedRows == 0)
        {
            await transaction.RollbackAsync();
            await RevokeTokenFamilyAsync(existingToken.TokenFamilyId, now);
            return null;
        }

        var replacementToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = identityUser.Id,
            TokenHash = newTokenHash,
            TokenFamilyId = existingToken.TokenFamilyId,
            CreatedAt = now,
            ExpiresAt = nextExpiresAt,
            AbsoluteExpiresAt = existingToken.AbsoluteExpiresAt,
            CreatedByIp = ipAddress
        };

        _context.RefreshTokens.Add(replacementToken);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return BuildAuthSessionResult(domainUser, newRawRefreshToken, now);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var tokenHash = ComputeSha256Hash(refreshToken);

        await _context.RefreshTokens
            .Where(rt => rt.TokenHash == tokenHash && rt.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.RevokedAt, DateTime.UtcNow));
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

    public async Task RequestPasswordSetupAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        var identityUser = await _userManager.FindByEmailAsync(email);
        if (identityUser is null)
            return;

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == identityUser.DomainUserId);

        if (domainUser is null || domainUser.Status != UserStatus.Active)
            return;

        if (await _userManager.HasPasswordAsync(identityUser))
            return;

        await SendPasswordTokenEmailAsync(
            identityUser,
            domainUser,
            "/Auth/SetPassword",
            "MDMS — Set Up Your Password",
            "Your MDMS account has been provisioned. Click the link below to set your password:",
            "Set Up Password");
    }

    public async Task<bool> SendPasswordSetupEmailAsync(Guid userId)
    {
        var identityUser = await _userManager.Users
            .FirstOrDefaultAsync(u => u.DomainUserId == userId);

        if (identityUser is null)
            return false;

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (domainUser is null || domainUser.Status != UserStatus.Active)
            return false;

        if (await _userManager.HasPasswordAsync(identityUser))
            return false;

        await SendPasswordTokenEmailAsync(
            identityUser,
            domainUser,
            "/Auth/SetPassword",
            "MDMS — Set Up Your Password",
            "Your MDMS account has been provisioned. Click the link below to set your password:",
            "Set Up Password");
        return true;
    }

    public async Task<bool> SetPasswordAsync(SetPasswordRequest request)
    {
        var identityUser = await _userManager.FindByEmailAsync(
            request.Email
        );

        if (identityUser == null)
        {
            _logger.LogWarning("SetPassword failed: Identity user not found for {Email}", request.Email);
            return false;
        }

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == identityUser.DomainUserId);

        if (domainUser == null ||
            domainUser.Status != UserStatus.Active)
        {
            _logger.LogWarning("SetPassword failed: Domain user missing or inactive for {Email}", request.Email);
            return false;
        }

        // SetPasswordAsync is intended for users without a password.
        // Reject requests if a password has already been configured.
        if (await _userManager.HasPasswordAsync(identityUser))
        {
            _logger.LogWarning("SetPassword failed: Account already has a password for {Email}", request.Email);
            return false;
        }

        var result = await _userManager.ResetPasswordAsync(
            identityUser,
            request.Token,
            request.NewPassword
        );

        if (!result.Succeeded)
        {
            _logger.LogWarning(
                "SetPassword failed for {Email}: {Errors}",
                request.Email,
                string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}")));
        }

        return result.Succeeded;
    }

    public async Task ForgotPasswordAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        var identityUser = await _userManager.FindByEmailAsync(email);
        if (identityUser is null)
            return;

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == identityUser.DomainUserId);

        if (domainUser is null || domainUser.Status != UserStatus.Active)
            return;

        if (!await _userManager.HasPasswordAsync(identityUser))
            return;

        await SendPasswordTokenEmailAsync(
            identityUser,
            domainUser,
            "/Auth/ResetPassword",
            "MDMS — Reset Your Password",
            "We received a request to reset your MDMS password. Click the link below to choose a new password:",
            "Reset Password");
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var identityUser = await _userManager.FindByEmailAsync(request.Email);
        if (identityUser is null)
            return false;

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == identityUser.DomainUserId);

        if (domainUser is null || domainUser.Status != UserStatus.Active)
            return false;

        if (!await _userManager.HasPasswordAsync(identityUser))
            return false;

        var result = await _userManager.ResetPasswordAsync(
            identityUser,
            request.Token,
            request.NewPassword);

        if (!result.Succeeded)
            return false;

        await _userManager.SetLockoutEndDateAsync(identityUser, null);
        await _userManager.ResetAccessFailedCountAsync(identityUser);

        // Invalidate all existing refresh-token sessions after a password reset.
        await RevokeAllUserTokensAsync(identityUser.Id, DateTime.UtcNow);

        return true;
    }

    public async Task<ServiceResult> ProvisionAccountAsync(
        User domainUser,
        bool sendPasswordSetupEmail = true)
    {
        var existingByDomainId = await _userManager.Users
            .FirstOrDefaultAsync(u => u.DomainUserId == domainUser.Id);
        if (existingByDomainId is not null)
            return ServiceResult.Success();

        var existingByEmail = await _userManager.FindByEmailAsync(domainUser.Email);
        if (existingByEmail is not null)
        {
            return ServiceResult.Failure(
                $"Email '{domainUser.Email}' is already registered.",
                ServiceErrorType.Conflict);
        }

        var identityUser = new ApplicationUser
        {
            DomainUserId = domainUser.Id,
            UserName = domainUser.Email,
            Email = domainUser.Email,
            PhoneNumber = domainUser.Phone,
            EmailConfirmed = false
        };

        var createResult = await _userManager.CreateAsync(identityUser);
        if (!createResult.Succeeded)
        {
            return ServiceResult.Failure(
                string.Join("; ", createResult.Errors.Select(e => e.Description)),
                ServiceErrorType.Validation);
        }

        var roleName = domainUser.Role.ToString();
        var roleResult = await _userManager.AddToRoleAsync(identityUser, roleName);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(identityUser);
            return ServiceResult.Failure(
                string.Join("; ", roleResult.Errors.Select(e => e.Description)),
                ServiceErrorType.Validation);
        }

        if (sendPasswordSetupEmail && domainUser.Status == UserStatus.Active)
        {
            await SendPasswordTokenEmailAsync(
                identityUser,
                domainUser,
                "/Auth/SetPassword",
                "MDMS — Set Up Your Password",
                "Your MDMS account has been provisioned. Click the link below to set your password:",
                "Set Up Password");
        }

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SyncAccountAsync(User domainUser)
    {
        var identityUser = await _userManager.Users
            .FirstOrDefaultAsync(u => u.DomainUserId == domainUser.Id);

        if (identityUser is null)
            return await ProvisionAccountAsync(domainUser, sendPasswordSetupEmail: false);

        if (!string.Equals(identityUser.Email, domainUser.Email, StringComparison.OrdinalIgnoreCase))
        {
            var emailOwner = await _userManager.FindByEmailAsync(domainUser.Email);
            if (emailOwner is not null && emailOwner.Id != identityUser.Id)
            {
                return ServiceResult.Failure(
                    $"Email '{domainUser.Email}' is already registered to another account.",
                    ServiceErrorType.Conflict);
            }

            var emailResult = await _userManager.SetEmailAsync(identityUser, domainUser.Email);
            if (!emailResult.Succeeded)
            {
                return ServiceResult.Failure(
                    string.Join("; ", emailResult.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }

            var userNameResult = await _userManager.SetUserNameAsync(identityUser, domainUser.Email);
            if (!userNameResult.Succeeded)
            {
                return ServiceResult.Failure(
                    string.Join("; ", userNameResult.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }
        }

        if (identityUser.PhoneNumber != domainUser.Phone)
        {
            var phoneResult = await _userManager.SetPhoneNumberAsync(identityUser, domainUser.Phone);
            if (!phoneResult.Succeeded)
            {
                return ServiceResult.Failure(
                    string.Join("; ", phoneResult.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }
        }

        var expectedRole = domainUser.Role.ToString();
        var currentRoles = await _userManager.GetRolesAsync(identityUser);
        var rolesToRemove = currentRoles
            .Where(r => !string.Equals(r, expectedRole, StringComparison.Ordinal))
            .ToList();

        if (rolesToRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(identityUser, rolesToRemove);
            if (!removeResult.Succeeded)
            {
                return ServiceResult.Failure(
                    string.Join("; ", removeResult.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }
        }

        if (!currentRoles.Contains(expectedRole))
        {
            var addRoleResult = await _userManager.AddToRoleAsync(identityUser, expectedRole);
            if (!addRoleResult.Succeeded)
            {
                return ServiceResult.Failure(
                    string.Join("; ", addRoleResult.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }
        }

        return ServiceResult.Success();
    }

    public async Task RevokeUserSessionsAsync(Guid domainUserId)
    {
        var identityUser = await _userManager.Users
            .FirstOrDefaultAsync(u => u.DomainUserId == domainUserId);

        if (identityUser is not null)
        {
            await RevokeAllUserTokensAsync(identityUser.Id, DateTime.UtcNow);
        }
    }

    private async Task SendPasswordTokenEmailAsync(
        ApplicationUser identityUser,
        User domainUser,
        string relativePath,
        string subject,
        string introText,
        string linkText)
    {
        var token = await _userManager.GeneratePasswordResetTokenAsync(identityUser);
        var frontendBaseUrl = (_configuration["Frontend:BaseUrl"] ?? "http://localhost:5137").TrimEnd('/');
        var actionUrl =
            $"{frontendBaseUrl}{relativePath}" +
            $"?email={Uri.EscapeDataString(domainUser.Email)}" +
            $"&token={Uri.EscapeDataString(token)}";

        var safeName = WebUtility.HtmlEncode(domainUser.FullName);
        var safeIntro = WebUtility.HtmlEncode(introText);
        var safeUrl = WebUtility.HtmlEncode(actionUrl);
        var safeLinkText = WebUtility.HtmlEncode(linkText);

        var htmlBody = $"""
            <p>Hello {safeName},</p>
            <p>{safeIntro}</p>
            <p><a href="{safeUrl}">{safeLinkText}</a></p>
            <p>If you did not request this email, you can safely ignore it.</p>
            """;

        await _emailService.SendEmailAsync(
            domainUser.Email,
            subject,
            htmlBody);
    }

    private AuthSessionResult BuildAuthSessionResult(
        User domainUser,
        string rawRefreshToken,
        DateTime issuedAtUtc)
    {
        var accessToken = _jwtTokenService.GenerateAccessToken(domainUser);
        var expirationMinutes = GetConfigInt(
            "Jwt:AccessTokenExpirationMinutes",
            DefaultAccessTokenExpirationMinutes);

        return new AuthSessionResult
        {
            LoginResponse = new LoginResponse
            {
                AccessToken = accessToken,
                ExpiresAt = issuedAtUtc.AddMinutes(expirationMinutes),
                UserId = domainUser.Id,
                FullName = domainUser.FullName,
                Email = domainUser.Email,
                Role = domainUser.Role.ToString(),
                ZoneId = domainUser.ZoneId
            },
            RefreshToken = rawRefreshToken
        };
    }

    private async Task RevokeTokenFamilyAsync(Guid tokenFamilyId, DateTime revokedAtUtc)
    {
        await _context.RefreshTokens
            .Where(rt => rt.TokenFamilyId == tokenFamilyId && rt.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.RevokedAt, revokedAtUtc));
    }

    private async Task RevokeAllUserTokensAsync(Guid identityUserId, DateTime revokedAtUtc)
    {
        await _context.RefreshTokens
            .Where(rt => rt.UserId == identityUserId && rt.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.RevokedAt, revokedAtUtc));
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
