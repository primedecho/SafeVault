using System.Security.Claims;
using SafeVault.Web.Models;
using SafeVault.Web.Security;

namespace SafeVault.Tests;

/// <summary>
/// Unit tests for profile ownership rules.
/// </summary>
public class TestProfileAccess
{
    [Test]
    public void AnonymousUser_CannotViewProfile()
    {
        var allowed = ProfileAccess.CanView(new ClaimsPrincipal(new ClaimsIdentity()), Profile("ada_vault"));

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void StandardUser_CanViewOwnProfile()
    {
        var allowed = ProfileAccess.CanView(User("owner_user", AppRoles.User), Profile("owner_user"));

        Assert.That(allowed, Is.True);
    }

    [Test]
    public void StandardUser_CanViewOwnProfileIgnoringUsernameCase()
    {
        var allowed = ProfileAccess.CanView(User("Owner_User", AppRoles.User), Profile("owner_user"));

        Assert.That(allowed, Is.True);
    }

    [Test]
    public void StandardUser_CannotViewAnotherUsersProfile()
    {
        var allowed = ProfileAccess.CanView(User("owner_user", AppRoles.User), Profile("ada_vault"));

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void Administrator_CanViewAnotherUsersProfile()
    {
        var allowed = ProfileAccess.CanView(User("safevault_admin", AppRoles.Admin), Profile("ada_vault"));

        Assert.That(allowed, Is.True);
    }

    private static ClaimsPrincipal User(string username, string role) =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, username), new Claim(ClaimTypes.Role, role)],
            authenticationType: "Test"));

    private static UserProfile Profile(string username) => new()
    {
        UserId = 1,
        Username = username,
        Email = $"{username}@example.com"
    };
}
