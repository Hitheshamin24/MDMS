using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.Users;

public class UpdateProfileRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 7)]
    public string Phone { get; set; } = string.Empty;
}
