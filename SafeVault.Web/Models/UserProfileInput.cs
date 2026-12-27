using System.ComponentModel.DataAnnotations;
using SafeVault.Web.Validation;

namespace SafeVault.Web.Models;

/// <summary>
/// Strongly typed input for the SafeVault user profile form.
/// Validation attributes are the server-side source of truth.
/// </summary>
public class UserProfileInput
{
    public const int UsernameMinLength = 3;
    public const int UsernameMaxLength = 32;
    public const int EmailMaxLength = 254;
    public const string UsernameAllowedCharactersPattern = "^[A-Za-z0-9_-]+$";

    [Required(ErrorMessage = "Username is required.")]
    [StringLength(
        UsernameMaxLength,
        MinimumLength = UsernameMinLength,
        ErrorMessage = "Username must be between {2} and {1} characters.")]
    [RegularExpression(
        UsernameAllowedCharactersPattern,
        ErrorMessage = "Username may contain only letters, digits, underscores, and hyphens.")]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [StringLength(
        EmailMaxLength,
        ErrorMessage = "Email address must be {1} characters or fewer.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StrictEmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;
}
