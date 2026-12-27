using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SafeVault.Web.Data;
using SafeVault.Web.Models;
using SafeVault.Web.Security;

namespace SafeVault.Web.Pages.Profiles;

[Authorize]
public class SearchModel : PageModel
{
    private readonly IUserProfileRepository _repository;
    private readonly ILogger<SearchModel> _logger;

    public SearchModel(IUserProfileRepository repository, ILogger<SearchModel> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    [BindProperty]
    public ProfileSearchInput Input { get; set; } = new();

    public UserProfile? Match { get; private set; }

    public bool SearchCompleted { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            Match = await _repository.FindByUsernameAsync(Input.Username, cancellationToken);
            if (Match is not null && !ProfileAccess.CanView(User, Match))
            {
                Match = null;
            }

            SearchCompleted = true;
            return Page();
        }
        catch (DataAccessException ex)
        {
            _logger.LogError(ex, "Unable to search for a user profile.");
            ModelState.AddModelError(string.Empty, "The search could not be completed. Please try again later.");
            return Page();
        }
    }
}
