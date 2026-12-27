using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using SafeVault.Web.Data;
using SafeVault.Web.Models;
using SafeVault.Web.Security;

namespace SafeVault.Web.Pages.Account;

public class RegisterModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IUserProfileRepository _profiles;
    private readonly AdminProvisioningOptions _adminProvisioning;
    private readonly ILogger<RegisterModel> _logger;

    public RegisterModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        IUserProfileRepository profiles,
        IOptions<AdminProvisioningOptions> adminProvisioning,
        ILogger<RegisterModel> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _profiles = profiles;
        _adminProvisioning = adminProvisioning.Value;
        _logger = logger;
    }

    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!string.IsNullOrWhiteSpace(_adminProvisioning.Username) &&
            string.Equals(Input.Username, _adminProvisioning.Username, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("Input.Username", "That username is reserved.");
            return Page();
        }

        var user = new IdentityUser
        {
            UserName = Input.Username,
            Email = Input.Email
        };

        var createResult = await _userManager.CreateAsync(user, Input.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.User);
        if (!roleResult.Succeeded)
        {
            _logger.LogError("Unable to assign the User role to a newly registered account.");
            ModelState.AddModelError(string.Empty, "The account could not be created. Please try again later.");
            return Page();
        }

        try
        {
            var profileResult = await _profiles.CreateAsync(Input.Username, Input.Email, cancellationToken);
            if (profileResult.DuplicateUsername)
            {
                _logger.LogInformation("Identity account created for an existing profile username.");
            }
        }
        catch (DataAccessException ex)
        {
            _logger.LogError(ex, "Identity account was created, but the profile record could not be stored.");
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToPage("/Dashboard/Index");
    }
}
