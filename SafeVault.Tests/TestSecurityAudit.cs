using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SafeVault.Web.Data;
using SafeVault.Web.Security;

namespace SafeVault.Tests;

/// <summary>
/// Defensive checks against the local test host and isolated databases.
/// </summary>
public class TestSecurityAudit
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
    public async Task User_CannotCreateProfileForAnotherUsername()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "audit_user", "audit.user@example.com");

        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Profile");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "other_profile",
            ["Input.Email"] = "other.profile@example.com",
            ["__RequestVerificationToken"] = token
        });

        var response = await _client.PostAsync("/Profile", content);
        var html = await response.Content.ReadAsStringAsync();

        using var scope = _factory.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var created = await profiles.FindByUsernameAsync("other_profile");

        Assert.That(created, Is.Null);
        Assert.That(html, Does.Not.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("You can only create a profile for your own account."));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Registration_RejectsReservedAdministratorUsername()
    {
        await using var factory = new SafeVaultWebApplicationFactoryWithoutAdmin();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(client, "/Account/Register");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = AuthTestHelper.AdminUsername,
            ["Input.Email"] = "reserved.admin@example.com",
            ["Input.Password"] = AuthTestHelper.UserPassword,
            ["Input.ConfirmPassword"] = AuthTestHelper.UserPassword,
            ["__RequestVerificationToken"] = token
        });

        var response = await client.PostAsync("/Account/Register", content);
        var html = await response.Content.ReadAsStringAsync();

        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var reserved = await userManager.FindByNameAsync(AuthTestHelper.AdminUsername);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("That username is reserved."));
        Assert.That(reserved, Is.Null);
    }

    [Test]
    public async Task ExistingAccount_IsNotElevatedToAdminByProvisioning()
    {
        await using var factory = new SafeVaultWebApplicationFactoryWithoutAdmin();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        using (var setupScope = factory.Services.CreateScope())
        {
            var userManager = setupScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var existing = new IdentityUser
            {
                UserName = AuthTestHelper.AdminUsername,
                Email = "taken.admin@example.com"
            };
            Assert.That((await userManager.CreateAsync(existing, AuthTestHelper.UserPassword)).Succeeded, Is.True);
            Assert.That((await userManager.AddToRoleAsync(existing, AppRoles.User)).Succeeded, Is.True);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var initializer = new IdentityRoleInitializer(
                scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(),
                scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>(),
                Options.Create(new AdminProvisioningOptions
                {
                    Enabled = true,
                    Username = AuthTestHelper.AdminUsername,
                    Email = "safevault.admin@example.com",
                    Password = AuthTestHelper.AdminPassword
                }),
                scope.ServiceProvider.GetRequiredService<IHostEnvironment>(),
                scope.ServiceProvider.GetRequiredService<ILogger<IdentityRoleInitializer>>());

            await initializer.InitializeAsync();

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var user = await userManager.FindByNameAsync(AuthTestHelper.AdminUsername);
            var roles = await userManager.GetRolesAsync(user!);

            Assert.That(roles, Does.Not.Contain(AppRoles.Admin));
            Assert.That(roles, Does.Contain(AppRoles.User));
        }
    }

    [Test]
    public async Task Login_ExternalReturnUrl_DoesNotRedirectOffSite()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "return_user", "return.user@example.com");
        await LogoutAsync();

        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Account/Login?ReturnUrl=https://evil.example");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "return_user",
            ["Input.Password"] = AuthTestHelper.UserPassword,
            ["__RequestVerificationToken"] = token
        });

        var response = await _client.PostAsync("/Account/Login?ReturnUrl=https://evil.example", content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Not.Contain("evil.example"));
        Assert.That(response.Headers.Location?.IsAbsoluteUri == true
            ? response.Headers.Location!.Host
            : "localhost", Is.Not.EqualTo("evil.example"));
    }

    [Test]
    public async Task Logout_WithoutAntiForgeryToken_IsRejected()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "csrf_user", "csrf.user@example.com");

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>());
        var response = await _client.PostAsync("/Account/Logout", content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var dashboard = await _client.GetAsync("/Dashboard");
        Assert.That(dashboard.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Responses_IncludeBrowserSecurityHeaders()
    {
        var response = await _client.GetAsync("/");

        Assert.That(response.Headers.Contains("X-Content-Type-Options"), Is.True);
        Assert.That(response.Headers.GetValues("X-Content-Type-Options"), Does.Contain("nosniff"));
        Assert.That(response.Headers.Contains("X-Frame-Options"), Is.True);
        Assert.That(response.Headers.GetValues("X-Frame-Options"), Does.Contain("DENY"));
        Assert.That(response.Headers.Contains("Content-Security-Policy"), Is.True);
        Assert.That(response.Headers.GetValues("Referrer-Policy"), Does.Contain("no-referrer"));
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
}

internal sealed class SafeVaultWebApplicationFactoryWithoutAdmin : SafeVaultWebApplicationFactory
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("AdminProvisioning:Enabled", "false");
    }
}
