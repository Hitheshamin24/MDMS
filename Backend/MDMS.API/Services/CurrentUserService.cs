using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;

namespace MDMS.API.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Email =>
        Principal?.FindFirstValue(ClaimTypes.Email)
        ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Email);

    public UserRole? Role
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.Role)
                      ?? Principal?.FindFirstValue("role");

            return Enum.TryParse<UserRole>(raw, ignoreCase: true, out var role)
                ? role
                : null;
        }
    }

    public Guid? ZoneId
    {
        get
        {
            var raw = Principal?.FindFirstValue("zoneId");
            return Guid.TryParse(raw, out var zoneId) ? zoneId : null;
        }
    }

    public bool IsEnterpriseAdmin => Role == UserRole.EnterpriseAdmin;

    public bool IsZoneAdmin => Role == UserRole.ZoneAdmin;

    public bool IsCustomer => Role == UserRole.Customer;
}
