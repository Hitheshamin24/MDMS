
using MDMS.Application.DTOs.Auth;

namespace MDMS.Application.Interfaces;

public interface IAuthService
{
    Task<AuthSessionResult?> LoginAsync(LoginRequest request, string? ipAddress = null);

    Task<AuthSessionResult?> RefreshTokenAsync(string refreshToken, string? ipAddress = null);

    Task<string?> GeneratePasswordSetupTokenAsync(Guid userId);

    Task<bool> SetPasswordAsync(SetPasswordRequest request);
}
