using MDMS.Application.Common;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Users;

public class UserQueryRequest : BaseQueryRequest
{
    public Guid? ZoneId { get; set; }

    public UserRole? Role { get; set; }

    public UserStatus? Status { get; set; }
}
