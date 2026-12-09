using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.Models.Auth;

public class ResetPasswordViewModel
{
    [Display(Name = "Email")]
    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress(ErrorMessage = "The {0} field is not a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Token")]
    [Required(ErrorMessage = "The {0} field is required.")]
    public string Token { get; set; } = string.Empty;

    [Display(Name = "New Password")]
    [Required(ErrorMessage = "The {0} field is required.")]
    [MinLength(8, ErrorMessage = "The field {0} must be a minimum length of {1}.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Display(Name = "Confirm Password")]
    [Required(ErrorMessage = "The {0} field is required.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}
