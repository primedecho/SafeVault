using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Web.Security;

namespace SafeVault.Tests;

public class TestAuthentication
{
    private const string ValidUsername = "vault_user";
    private const string ValidEmail = "vault.user@example.com";
    private const string ValidPassword = "Vault!User1234";

    private SafeVaultWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new SafeVaultWebApplicationFactory();
        _client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task Register_ValidAccount_SignsInAndHashesPassword()
    {
        var response = await PostRegisterAsync(ValidUsername, ValidEmail, ValidPassword, ValidPassword);
        var home = await _client.GetAsync("/");
        var homeHtml = await home.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Contain("/Dashboard"));
        Assert.That(homeHtml, Does.Contain(ValidUsername));
        Assert.That(homeHtml, Does.Contain("Log out"));
        Assert.That(homeHtml, Does.Not.Contain(ValidPassword));

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByNameAsync(ValidUsername);

        Assert.That(user, Is.Not.Null);
        Assert.That(user!.PasswordHash, Is.Not.Null.And.Not.Empty);
        Assert.That(user.PasswordHash, Does.Not.Contain(ValidPassword));
        Assert.That(await userManager.CheckPasswordAsync(user, ValidPassword), Is.True);

        var storedHash = await ReadPasswordHashAsync(ValidUsername);
        Assert.That(storedHash, Is.Not.EqualTo(ValidPassword));
        Assert.That(storedHash, Does.Not.Contain(ValidPassword));
    }

    [Test]
    public async Task Register_WeakPassword_IsRejected()
    {
        var response = await PostRegisterAsync(ValidUsername, ValidEmail, "password", "password");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("Password"));
        Assert.That(await UserExistsAsync(ValidUsername), Is.False);
    }

    [Test]
    public async Task Register_EmptyFields_IsRejected()
    {
        var response = await PostRegisterAsync("", "", "", "");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("Username is required."));
        Assert.That(html, Does.Contain("Email address is required."));
        Assert.That(html, Does.Contain("Password is required."));
        Assert.That(await UserExistsAsync(ValidUsername), Is.False);
    }

    [Test]
    public async Task Register_InvalidEmail_IsRejected()
    {
        var response = await PostRegisterAsync(ValidUsername, "not-an-email", ValidPassword, ValidPassword);
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("Enter a valid email address."));
        Assert.That(await UserExistsAsync(ValidUsername), Is.False);
    }

    [Test]
    public async Task Register_PasswordMismatch_IsRejected()
    {
        var response = await PostRegisterAsync(ValidUsername, ValidEmail, ValidPassword, "Vault!User9999");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("The password and confirmation password do not match."));
        Assert.That(await UserExistsAsync(ValidUsername), Is.False);
    }

    [Test]
    public async Task Register_DuplicateUsername_IsRejected()
    {
        await RegisterWithoutFollowingRedirectAsync();
        await PostLogoutAsync();

        var response = await PostRegisterAsync(ValidUsername, "other.user@example.com", ValidPassword, ValidPassword);
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("already taken").IgnoreCase);
        Assert.That(await CountUsersAsync(ValidUsername), Is.EqualTo(1));
    }

    [Test]
    public async Task Register_DoesNotStorePlaintextPassword()
    {
        await RegisterWithoutFollowingRedirectAsync();

        var storedHash = await ReadPasswordHashAsync(ValidUsername);
        Assert.That(storedHash, Is.Not.EqualTo(ValidPassword));
        Assert.That(storedHash, Does.Not.Contain(ValidPassword));
        Assert.That(storedHash, Does.StartWith("AQAAAA"));
    }

    [Test]
    public async Task NewlyRegisteredAccount_ReceivesUserRoleOnly()
    {
        await RegisterWithoutFollowingRedirectAsync();

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByNameAsync(ValidUsername);
        var roles = await userManager.GetRolesAsync(user!);

        Assert.That(roles, Is.EquivalentTo(new[] { AppRoles.User }));
        Assert.That(roles, Does.Not.Contain(AppRoles.Admin));
    }

    [Test]
    public async Task Registration_IgnoresCallerSuppliedAdminRole()
    {
        var token = await GetAntiForgeryTokenAsync("/Account/Register");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "sneaky_user",
            ["Input.Email"] = "sneaky.user@example.com",
            ["Input.Password"] = ValidPassword,
            ["Input.ConfirmPassword"] = ValidPassword,
            ["Role"] = AppRoles.Admin,
            ["Input.Role"] = AppRoles.Admin,
            ["__RequestVerificationToken"] = token
        });

        var response = await _client.PostAsync("/Account/Register", content);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByNameAsync("sneaky_user");
        var roles = await userManager.GetRolesAsync(user!);

        Assert.That(user, Is.Not.Null);
        Assert.That(roles, Is.EquivalentTo(new[] { AppRoles.User }));
        Assert.That(roles, Does.Not.Contain(AppRoles.Admin));
    }

    [Test]
    public async Task Login_ValidCredentials_Succeeds()
    {
        await RegisterWithoutFollowingRedirectAsync();
        await PostLogoutAsync();

        var response = await PostLoginAsync(ValidUsername, ValidPassword);
        var homeHtml = await (await _client.GetAsync("/")).Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Contain("/Dashboard"));
        Assert.That(homeHtml, Does.Contain(ValidUsername));
        Assert.That(homeHtml, Does.Contain("Log out"));
        AssertAuthCookieIssued(response);

        var dashboard = await _client.GetAsync("/Dashboard");
        Assert.That(dashboard.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Login_InvalidPassword_ReturnsGenericFailure()
    {
        await RegisterWithoutFollowingRedirectAsync();
        await PostLogoutAsync();

        var response = await PostLoginAsync(ValidUsername, "Wrong!Password1");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("Invalid login attempt."));
        Assert.That(html, Does.Not.Contain("Wrong!Password1"));
        Assert.That(html, Does.Not.Contain("locked"));
        AssertNoAuthCookie(response);
    }

    [Test]
    public async Task Login_UnknownUser_ReturnsSameGenericFailure()
    {
        var response = await PostLoginAsync("missing_user", ValidPassword);
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("Invalid login attempt."));
        Assert.That(html, Does.Not.Contain("not found"));
        AssertNoAuthCookie(response);
    }

    [Test]
    public async Task Login_RepeatedFailures_LockOutAccountAndKeepGenericMessage()
    {
        await RegisterWithoutFollowingRedirectAsync();
        await PostLogoutAsync();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failed = await PostLoginAsync(ValidUsername, "Wrong!Password1");
            var failedHtml = await failed.Content.ReadAsStringAsync();
            Assert.That(failedHtml, Does.Contain("Invalid login attempt."));
        }

        var lockedResponse = await PostLoginAsync(ValidUsername, ValidPassword);
        var lockedHtml = await lockedResponse.Content.ReadAsStringAsync();
        var homeHtml = await (await _client.GetAsync("/")).Content.ReadAsStringAsync();

        Assert.That(lockedHtml, Does.Contain("Invalid login attempt."));
        Assert.That(lockedHtml, Does.Not.Contain("locked out"));
        Assert.That(homeHtml, Does.Not.Contain("Log out"));
        AssertNoAuthCookie(lockedResponse);
    }

    [Test]
    public async Task Logout_ClearsAuthenticationCookie()
    {
        await RegisterWithoutFollowingRedirectAsync();

        var logoutResponse = await PostLogoutAsync();
        var homeHtml = await (await _client.GetAsync("/")).Content.ReadAsStringAsync();

        Assert.That(logoutResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(homeHtml, Does.Contain("Log in"));
        Assert.That(homeHtml, Does.Not.Contain("Log out"));

        var dashboard = await _client.GetAsync("/Dashboard");
        Assert.That(dashboard.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(dashboard.Headers.Location?.OriginalString, Does.Contain("/Account/Login"));
    }

    [Test]
    public async Task Login_WithoutAntiForgeryToken_IsRejected()
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = ValidUsername,
            ["Input.Password"] = ValidPassword
        });

        var response = await _client.PostAsync("/Account/Login", content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task AuthenticationForms_IncludeAntiForgeryTokens()
    {
        var loginHtml = await (await _client.GetAsync("/Account/Login")).Content.ReadAsStringAsync();
        var registerHtml = await (await _client.GetAsync("/Account/Register")).Content.ReadAsStringAsync();

        Assert.That(loginHtml, Does.Contain("__RequestVerificationToken"));
        Assert.That(registerHtml, Does.Contain("__RequestVerificationToken"));
    }

    private async Task RegisterWithoutFollowingRedirectAsync()
    {
        var response = await PostRegisterAsync(ValidUsername, ValidEmail, ValidPassword, ValidPassword);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
    }

    private async Task<HttpResponseMessage> PostRegisterAsync(
        string username,
        string email,
        string password,
        string confirmPassword)
    {
        var token = await GetAntiForgeryTokenAsync("/Account/Register");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = username,
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["Input.ConfirmPassword"] = confirmPassword,
            ["__RequestVerificationToken"] = token
        });

        return await _client.PostAsync("/Account/Register", content);
    }

    private async Task<HttpResponseMessage> PostLoginAsync(string username, string password)
    {
        var token = await GetAntiForgeryTokenAsync("/Account/Login");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = username,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = token
        });

        return await _client.PostAsync("/Account/Login", content);
    }

    private async Task<HttpResponseMessage> PostLogoutAsync()
    {
        var token = await GetAntiForgeryTokenAsync("/");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });

        return await _client.PostAsync("/Account/Logout", content);
    }

    private async Task<string> GetAntiForgeryTokenAsync(string path)
    {
        var html = await (await _client.GetAsync(path)).Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");

        Assert.That(match.Success, Is.True, $"The page {path} must include an anti-forgery token.");
        return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
    }

    private async Task<bool> UserExistsAsync(string username)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        return await userManager.FindByNameAsync(username) is not null;
    }

    private async Task<int> CountUsersAsync(string username)
    {
        await using var connection = new SqliteConnection($"Data Source={_factory.IdentityDatabasePath}");
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM AspNetUsers WHERE UserName = $username;";
        command.Parameters.AddWithValue("$username", username);

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private async Task<string> ReadPasswordHashAsync(string username)
    {
        await using var connection = new SqliteConnection($"Data Source={_factory.IdentityDatabasePath}");
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT PasswordHash FROM AspNetUsers WHERE UserName = $username;";
        command.Parameters.AddWithValue("$username", username);

        var result = await command.ExecuteScalarAsync();
        Assert.That(result, Is.Not.Null);
        return Convert.ToString(result)!;
    }

    private static void AssertAuthCookieIssued(HttpResponseMessage response)
    {
        Assert.That(response.Headers.TryGetValues("Set-Cookie", out var cookies), Is.True);
        Assert.That(
            cookies!.Any(cookie =>
                cookie.Contains("SafeVault.Auth", StringComparison.OrdinalIgnoreCase) &&
                cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase)),
            Is.True);
    }

    private static void AssertNoAuthCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return;
        }

        Assert.That(
            cookies.Any(cookie => cookie.StartsWith("SafeVault.Auth=", StringComparison.OrdinalIgnoreCase)),
            Is.False);
    }
}
