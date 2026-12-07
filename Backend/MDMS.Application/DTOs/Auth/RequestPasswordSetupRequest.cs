using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.Auth;

public class RequestPasswordSetupRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
