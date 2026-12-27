using System.Net;
using System.Text.RegularExpressions;

namespace SafeVault.Tests;

internal static class AuthTestHelper
{
    public const string AdminUsername = "safevault_admin";
    public const string AdminPassword = "Admin!Vault1234";
    public const string UserPassword = "Vault!User1234";

    public static async Task LoginAsAdminAsync(HttpClient client)
    {
        var response = await LoginAsync(client, AdminUsername, AdminPassword);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
    }

    public static async Task RegisterAndLoginAsUserAsync(HttpClient client, string username, string email)
    {
        var token = await GetAntiForgeryTokenAsync(client, "/Account/Register");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = username,
            ["Input.Email"] = email,
            ["Input.Password"] = UserPassword,
            ["Input.ConfirmPassword"] = UserPassword,
            ["__RequestVerificationToken"] = token
        });

        var response = await client.PostAsync("/Account/Register", content);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
    }

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password)
    {
        var token = await GetAntiForgeryTokenAsync(client, "/Account/Login");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = username,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = token
        });

        return await client.PostAsync("/Account/Login", content);
    }

    public static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string path)
    {
        var html = await (await client.GetAsync(path)).Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");

        Assert.That(match.Success, Is.True, $"The page {path} must include an anti-forgery token.");
        return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
    }
}
