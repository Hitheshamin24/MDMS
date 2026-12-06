
using MDMS.Application.DTOs.Auth;

namespace MDMS.Application.Interfaces;

public interface IAuthService
{
    Task<AuthSessionResult?> LoginAsync(LoginRequest request);

    Task<string?> GeneratePasswordSetupTokenAsync(Guid userId);

    Task<bool> SetPasswordAsync(SetPasswordRequest request);
}
