using System.ComponentModel.DataAnnotations;

namespace SafeVault.Web.Models;

/// <summary>
/// Strongly typed input for looking up a stored profile by username.
/// The submitted value is always sent to SQLite as a parameter.
/// </summary>
public class ProfileSearchInput
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(
        UserProfileInput.UsernameMaxLength,
        ErrorMessage = "Username must be {1} characters or fewer.")]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;
}
