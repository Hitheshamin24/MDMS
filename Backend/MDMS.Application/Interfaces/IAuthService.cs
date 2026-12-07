
using MDMS.Application.Common;
using MDMS.Application.DTOs.Auth;
using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IAuthService
{
    Task<AuthSessionResult?> LoginAsync(LoginRequest request, string? ipAddress = null);

    Task<AuthSessionResult?> RefreshTokenAsync(string refreshToken, string? ipAddress = null);

    Task LogoutAsync(string refreshToken);

    Task<string?> GeneratePasswordSetupTokenAsync(Guid userId);

    Task RequestPasswordSetupAsync(string email);

    Task<bool> SendPasswordSetupEmailAsync(Guid userId);

    Task<bool> SetPasswordAsync(SetPasswordRequest request);

    Task ForgotPasswordAsync(string email);

    Task<bool> ResetPasswordAsync(ResetPasswordRequest request);

    Task<ServiceResult> ProvisionAccountAsync(User domainUser, bool sendPasswordSetupEmail = true);

    Task<ServiceResult> SyncAccountAsync(User domainUser);

    Task RevokeUserSessionsAsync(Guid domainUserId);
}
