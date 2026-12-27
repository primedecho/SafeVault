using System.ComponentModel.DataAnnotations;
using SafeVault.Web.Validation;

namespace SafeVault.Web.Models;

public class RegisterInput
{
    public const int PasswordMinLength = 12;
    public const int PasswordMaxLength = 128;

    [Required(ErrorMessage = "Username is required.")]
    [StringLength(
        UserProfileInput.UsernameMaxLength,
        MinimumLength = UserProfileInput.UsernameMinLength,
        ErrorMessage = "Username must be between {2} and {1} characters.")]
    [RegularExpression(
        UserProfileInput.UsernameAllowedCharactersPattern,
        ErrorMessage = "Username may contain only letters, digits, underscores, and hyphens.")]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [StringLength(
        UserProfileInput.EmailMaxLength,
        ErrorMessage = "Email address must be {1} characters or fewer.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StrictEmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(
        PasswordMaxLength,
        MinimumLength = PasswordMinLength,
        ErrorMessage = "Password must be between {2} and {1} characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm the password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
