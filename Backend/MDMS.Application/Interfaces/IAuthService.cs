
using MDMS.Application.DTOs.Auth;

namespace MDMS.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
}
