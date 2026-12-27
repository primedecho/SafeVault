using System.ComponentModel.DataAnnotations;

namespace SafeVault.Web.Models;

public class LoginInput
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(UserProfileInput.UsernameMaxLength, ErrorMessage = "Username must be {1} characters or fewer.")]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;
}
