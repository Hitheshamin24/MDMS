using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.Models.Auth;

public class RequestPasswordSetupViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
