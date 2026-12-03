using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Users;

public class UserDto
{
    public Guid Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public UserRole Role { get; set; }

    public Guid? ZoneId { get; set; }

    public string? ZoneName { get; set; }

    public UserStatus Status { get; set; }
}