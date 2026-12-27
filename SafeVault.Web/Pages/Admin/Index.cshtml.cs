using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SafeVault.Web.Security;

namespace SafeVault.Web.Pages.Admin;

[Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
public class IndexModel : PageModel
{
    public void OnGet()
    {
    }
}
