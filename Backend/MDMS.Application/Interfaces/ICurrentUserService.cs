using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }

    string? Email { get; }

    UserRole? Role { get; }

    Guid? ZoneId { get; }

    bool IsAuthenticated { get; }

    bool IsEnterpriseAdmin { get; }

    bool IsZoneAdmin { get; }

    bool IsCustomer { get; }
}
