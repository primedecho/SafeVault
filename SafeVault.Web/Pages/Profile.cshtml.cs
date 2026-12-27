using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SafeVault.Web.Models;

namespace SafeVault.Web.Pages;

public class ProfileModel : PageModel
{
    [BindProperty]
    public UserProfileInput Input { get; set; } = new();

    public UserProfileInput? AcceptedProfile { get; private set; }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        // Client-side checks are optional UX. ModelState is validated on the server
        // with DataAnnotations before any submitted values are accepted.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Keep the accepted values exactly as submitted after they pass validation.
        AcceptedProfile = Input;
        return Page();
    }
}
