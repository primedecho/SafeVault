using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SafeVault.Web.Data;
using SafeVault.Web.Models;
using SafeVault.Web.Security;

namespace SafeVault.Web.Pages.Profiles;

[Authorize]
public class DetailsModel : PageModel
{
    private readonly IUserProfileRepository _repository;
    private readonly ILogger<DetailsModel> _logger;

    public DetailsModel(IUserProfileRepository repository, ILogger<DetailsModel> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public UserProfile? Profile { get; private set; }

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(long id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return NotFound();
        }

        try
        {
            Profile = await _repository.GetByIdAsync(id, cancellationToken);
            if (Profile is null)
            {
                return NotFound();
            }

            if (!ProfileAccess.CanView(User, Profile))
            {
                return Forbid();
            }

            return Page();
        }
        catch (DataAccessException ex)
        {
            _logger.LogError(ex, "Unable to retrieve user profile {UserId}.", id);
            ErrorMessage = "The profile could not be loaded. Please try again later.";
            Profile = null;
            return Page();
        }
    }
}
