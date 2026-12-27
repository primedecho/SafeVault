using SafeVault.Web.Security;

namespace SafeVault.Tests;

internal static class AuthorizationTestHelper
{
    public static void SignInAs(HttpClient client, string username, string role)
    {
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserHeader);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, username);
        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, role);
    }

    public static void SignInAsUser(HttpClient client, string username) =>
        SignInAs(client, username, AppRoles.User);

    public static void SignInAsAdmin(HttpClient client, string username = "mock_admin") =>
        SignInAs(client, username, AppRoles.Admin);

    public static void SignOut(HttpClient client)
    {
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserHeader);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeader);
    }
}
