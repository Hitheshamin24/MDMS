using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.Models.Auth;

public class RequestPasswordSetupViewModel
{
    [Display(Name = "Email")]
    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress(ErrorMessage = "The {0} field is not a valid email address.")]
    public string Email { get; set; } = string.Empty;
}
