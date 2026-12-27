using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SafeVault.Web.Data;
using SafeVault.Web.Models;
using SafeVault.Web.Security;

namespace SafeVault.Web.Pages;

[Authorize]
public class ProfileModel : PageModel
{
    private readonly IUserProfileRepository _repository;
    private readonly ILogger<ProfileModel> _logger;

    public ProfileModel(IUserProfileRepository repository, ILogger<ProfileModel> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    [BindProperty]
    public UserProfileInput Input { get; set; } = new();

    public UserProfile? AcceptedProfile { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Client-side checks are optional UX. ModelState is validated on the server
        // with DataAnnotations before any submitted values are accepted.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!User.IsInRole(AppRoles.Admin) &&
            !string.Equals(User.Identity?.Name, Input.Username, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("Input.Username", "You can only create a profile for your own account.");
            return Page();
        }

        try
        {
            var result = await _repository.CreateAsync(Input.Username, Input.Email, cancellationToken);
            if (result.DuplicateUsername)
            {
                ModelState.AddModelError("Input.Username", "That username is already taken.");
                return Page();
            }

            AcceptedProfile = result.Profile;
            return Page();
        }
        catch (DataAccessException ex)
        {
            _logger.LogError(ex, "Unable to save the submitted user profile.");
            ModelState.AddModelError(string.Empty, "The profile could not be saved. Please try again later.");
            return Page();
        }
    }
}
