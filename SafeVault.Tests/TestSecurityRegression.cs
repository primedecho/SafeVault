using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Web.Data;
using SafeVault.Web.Security;

namespace SafeVault.Tests;

/// <summary>
/// Integration regression tests for audit findings and remaining security controls.
/// Each test uses an isolated host and temporary databases.
/// </summary>
public class TestSecurityRegression
{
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
    public async Task Register_WithoutAntiForgeryToken_IsRejected()
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "csrf_register",
            ["Input.Email"] = "csrf.register@example.com",
            ["Input.Password"] = AuthTestHelper.UserPassword,
            ["Input.ConfirmPassword"] = AuthTestHelper.UserPassword
        });

        var response = await _client.PostAsync("/Account/Register", content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await UserExistsAsync("csrf_register"), Is.False);
    }

    [Test]
    public async Task Search_WithoutAntiForgeryToken_IsRejected()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "csrf_search", "csrf.search@example.com");

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "ada_vault"
        });

        var response = await _client.PostAsync("/Profiles/Search", content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Register_ScriptUsername_IsRejectedAndEncoded()
    {
        const string payload = "<script>alert(1)</script>";
        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Account/Register");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = payload,
            ["Input.Email"] = "xss.register@example.com",
            ["Input.Password"] = AuthTestHelper.UserPassword,
            ["Input.ConfirmPassword"] = AuthTestHelper.UserPassword,
            ["__RequestVerificationToken"] = token
        });

        var response = await _client.PostAsync("/Account/Register", content);
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("&lt;script&gt;alert(1)&lt;/script&gt;"));
        Assert.That(html, Does.Not.Contain(payload));
        Assert.That(await UserExistsAsync(payload), Is.False);
    }

    [Test]
    public async Task FailedRegistration_DoesNotRedisplayPassword()
    {
        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Account/Register");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "vault_user",
            ["Input.Email"] = "not-an-email",
            ["Input.Password"] = AuthTestHelper.UserPassword,
            ["Input.ConfirmPassword"] = AuthTestHelper.UserPassword,
            ["__RequestVerificationToken"] = token
        });

        var html = await (await _client.PostAsync("/Account/Register", content)).Content.ReadAsStringAsync();

        Assert.That(html, Does.Not.Contain(AuthTestHelper.UserPassword));
    }

    [Test]
    public async Task FailedLogin_DoesNotRedisplayPassword()
    {
        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Account/Login");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "missing_user",
            ["Input.Password"] = "Wrong!Password1",
            ["__RequestVerificationToken"] = token
        });

        var html = await (await _client.PostAsync("/Account/Login", content)).Content.ReadAsStringAsync();

        Assert.That(html, Does.Contain("Invalid login attempt."));
        Assert.That(html, Does.Not.Contain("Wrong!Password1"));
    }

    [Test]
    public async Task SuccessfulLogin_IssuesHttpOnlySameSiteCookie()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "cookie_user", "cookie.user@example.com");
        await LogoutAsync();

        var response = await AuthTestHelper.LoginAsync(_client, "cookie_user", AuthTestHelper.UserPassword);

        Assert.That(response.Headers.TryGetValues("Set-Cookie", out var cookies), Is.True);
        Assert.That(
            cookies!.Any(cookie =>
                cookie.Contains("SafeVault.Auth", StringComparison.OrdinalIgnoreCase) &&
                cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase) &&
                cookie.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase)),
            Is.True);
    }

    [Test]
    public async Task Login_ProtocolRelativeReturnUrl_DoesNotRedirectOffSite()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "return_user", "return.user@example.com");
        await LogoutAsync();

        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Account/Login?ReturnUrl=//evil.example");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "return_user",
            ["Input.Password"] = AuthTestHelper.UserPassword,
            ["__RequestVerificationToken"] = token
        });

        var response = await _client.PostAsync("/Account/Login?ReturnUrl=//evil.example", content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Not.Contain("evil.example"));
    }

    [Test]
    public async Task AuthenticatedUser_CannotReachAdminDashboard()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "plain_user", "plain.user@example.com");

        var response = await _client.GetAsync("/Admin");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Contain("/Account/AccessDenied"));
    }

    [Test]
    public async Task Login_ExtraAdminRoleField_DoesNotGrantAdministratorAccess()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "role_user", "role.user@example.com");
        await LogoutAsync();

        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Account/Login");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "role_user",
            ["Input.Password"] = AuthTestHelper.UserPassword,
            ["Role"] = AppRoles.Admin,
            ["Input.Role"] = AppRoles.Admin,
            ["__RequestVerificationToken"] = token
        });

        var login = await _client.PostAsync("/Account/Login", content);
        var admin = await _client.GetAsync("/Admin");

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByNameAsync("role_user");
        var roles = await userManager.GetRolesAsync(user!);

        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(roles, Is.EquivalentTo(new[] { AppRoles.User }));
        Assert.That(admin.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(admin.Headers.Location?.OriginalString, Does.Contain("/Account/AccessDenied"));
    }

    [Test]
    public async Task UserSearch_DoesNotRevealAnotherUsersProfile()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "search_user", "search.user@example.com");

        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Profiles/Search");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "ada_vault",
            ["__RequestVerificationToken"] = token
        });

        var html = await (await _client.PostAsync("/Profiles/Search", content)).Content.ReadAsStringAsync();

        Assert.That(html, Does.Contain("No profile was found"));
        Assert.That(html, Does.Not.Contain("ada.lovelace@example.com"));
        Assert.That(html, Does.Not.Contain("Profile found"));
    }

    [Test]
    public async Task User_CanCreateProfileForOwnAccountWhenMissing()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var user = new IdentityUser
            {
                UserName = "own_profile",
                Email = "own.profile@example.com"
            };
            Assert.That((await userManager.CreateAsync(user, AuthTestHelper.UserPassword)).Succeeded, Is.True);
            Assert.That((await userManager.AddToRoleAsync(user, AppRoles.User)).Succeeded, Is.True);
        }

        var login = await AuthTestHelper.LoginAsync(_client, "own_profile", AuthTestHelper.UserPassword);
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Profile");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "own_profile",
            ["Input.Email"] = "own.profile@example.com",
            ["__RequestVerificationToken"] = token
        });

        var html = await (await _client.PostAsync("/Profile", content)).Content.ReadAsStringAsync();

        using var verifyScope = _factory.Services.CreateScope();
        var profiles = verifyScope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var created = await profiles.FindByUsernameAsync("own_profile");

        Assert.That(html, Does.Contain("Profile accepted"));
        Assert.That(created, Is.Not.Null);
        Assert.That(created!.Email, Is.EqualTo("own.profile@example.com"));
    }

    [Test]
    public async Task UnauthenticatedProfilePost_DoesNotCreateAProfile()
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "anon_profile",
            ["Input.Email"] = "anon.profile@example.com"
        });

        var response = await _client.PostAsync("/Profile", content);

        using var scope = _factory.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest).Or.EqualTo(HttpStatusCode.Redirect));
        Assert.That(await profiles.FindByUsernameAsync("anon_profile"), Is.Null);
    }

    [Test]
    public async Task Search_InjectionPayload_DoesNotReturnDemonstrationProfiles()
    {
        await AuthTestHelper.LoginAsAdminAsync(_client);

        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Profiles/Search");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "' OR '1'='1",
            ["__RequestVerificationToken"] = token
        });

        var html = await (await _client.PostAsync("/Profiles/Search", content)).Content.ReadAsStringAsync();

        Assert.That(html, Does.Contain("No profile was found"));
        Assert.That(html, Does.Not.Contain("ada.lovelace@example.com"));
        Assert.That(html, Does.Not.Contain("Profile found"));
    }

    private async Task LogoutAsync()
    {
        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });
        await _client.PostAsync("/Account/Logout", content);
    }

    private async Task<bool> UserExistsAsync(string username)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        return await userManager.FindByNameAsync(username) is not null;
    }
}
