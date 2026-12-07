using System.ComponentModel.DataAnnotations;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Users;

public class CreateUserRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 7)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    public Guid? ZoneId { get; set; }

    public bool SendPasswordSetupEmail { get; set; } = true;
}
