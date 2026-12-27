using System.Security.Claims;
using SafeVault.Web.Models;

namespace SafeVault.Web.Security;

public static class ProfileAccess
{
    public static bool CanView(ClaimsPrincipal user, UserProfile profile)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        if (user.IsInRole(AppRoles.Admin))
        {
            return true;
        }

        return string.Equals(user.Identity.Name, profile.Username, StringComparison.OrdinalIgnoreCase);
    }
}
