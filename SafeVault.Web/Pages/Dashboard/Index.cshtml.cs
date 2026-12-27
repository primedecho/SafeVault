using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SafeVault.Web.Data;

namespace SafeVault.Web.Pages.Dashboard;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IUserProfileRepository _profiles;

    public IndexModel(IUserProfileRepository profiles)
    {
        _profiles = profiles;
    }

    public long? OwnProfileId { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(User.Identity?.Name))
        {
            return;
        }

        var profile = await _profiles.FindByUsernameAsync(User.Identity.Name, cancellationToken);
        OwnProfileId = profile?.UserId;
    }
}
