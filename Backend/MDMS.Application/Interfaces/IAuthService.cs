
using MDMS.Application.DTOs.Auth;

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
}
