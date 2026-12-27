using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Web.Data;
using SafeVault.Web.Security;

namespace SafeVault.Tests;

public class TestAuthorization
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
    public async Task Home_Register_And_Login_RemainPublic()
    {
        Assert.That((await _client.GetAsync("/")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await _client.GetAsync("/Account/Register")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await _client.GetAsync("/Account/Login")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task AnonymousUser_IsRedirectedFromDashboardAndAdminUrls()
    {
        var dashboard = await _client.GetAsync("/Dashboard");
        var admin = await _client.GetAsync("/Admin");

        Assert.That(dashboard.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(dashboard.Headers.Location?.OriginalString, Does.Contain("/Account/Login"));
        Assert.That(admin.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(admin.Headers.Location?.OriginalString, Does.Contain("/Account/Login"));
    }

    [Test]
    public async Task NewlyRegisteredAccount_ReceivesUserRoleOnly()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "role_user", "role.user@example.com");

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByNameAsync("role_user");
        var roles = await userManager.GetRolesAsync(user!);

        Assert.That(roles, Is.EquivalentTo(new[] { AppRoles.User }));
        Assert.That(roles, Does.Not.Contain(AppRoles.Admin));
    }

    [Test]
    public async Task Registration_IgnoresCallerSuppliedAdminRole()
    {
        var token = await AuthTestHelper.GetAntiForgeryTokenAsync(_client, "/Account/Register");
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "sneaky_user",
            ["Input.Email"] = "sneaky.user@example.com",
            ["Input.Password"] = AuthTestHelper.UserPassword,
            ["Input.ConfirmPassword"] = AuthTestHelper.UserPassword,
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

        Assert.That(roles, Is.EquivalentTo(new[] { AppRoles.User }));
    }

    [Test]
    public async Task UserRole_CanOpenDashboard_ButNotAdminDashboard()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "dash_user", "dash.user@example.com");

        var dashboard = await _client.GetAsync("/Dashboard");
        var dashboardHtml = await dashboard.Content.ReadAsStringAsync();
        var admin = await _client.GetAsync("/Admin");

        Assert.That(dashboard.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(dashboardHtml, Does.Contain("User dashboard"));
        Assert.That(dashboardHtml, Does.Contain("dash_user"));
        Assert.That(dashboardHtml, Does.Not.Contain(">Admin<"));
        Assert.That(admin.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(admin.Headers.Location?.OriginalString, Does.Contain("/Account/AccessDenied"));

        var denied = await _client.GetAsync("/Account/AccessDenied");
        var deniedHtml = await denied.Content.ReadAsStringAsync();
        Assert.That(denied.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(deniedHtml, Does.Contain("Access denied"));
        Assert.That(deniedHtml, Does.Contain("You do not have permission to view this page."));
    }

    [Test]
    public async Task AdminRole_CanOpenAdminAndUserDashboards()
    {
        await AuthTestHelper.LoginAsAdminAsync(_client);

        var dashboard = await _client.GetAsync("/Dashboard");
        var admin = await _client.GetAsync("/Admin");
        var adminHtml = await admin.Content.ReadAsStringAsync();

        Assert.That(dashboard.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(admin.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(adminHtml, Does.Contain("Admin dashboard"));
        Assert.That(adminHtml, Does.Contain(AuthTestHelper.AdminUsername));
    }

    [Test]
    public async Task User_CannotViewAnotherUsersProfile()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "owner_user", "owner.user@example.com");

        using var scope = _factory.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var other = await profiles.FindByUsernameAsync("ada_vault");
        Assert.That(other, Is.Not.Null);

        var response = await _client.GetAsync($"/Profiles/Details/{other!.UserId}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Contain("/Account/AccessDenied"));
    }

    [Test]
    public async Task User_CanViewOwnProfile()
    {
        await AuthTestHelper.RegisterAndLoginAsUserAsync(_client, "owner_user", "owner.user@example.com");

        using var scope = _factory.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var own = await profiles.FindByUsernameAsync("owner_user");
        Assert.That(own, Is.Not.Null);

        var response = await _client.GetAsync($"/Profiles/Details/{own!.UserId}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("owner_user"));
        Assert.That(html, Does.Contain("owner.user@example.com"));
    }

    [Test]
    public async Task Admin_CanViewAnotherUsersProfile()
    {
        await AuthTestHelper.LoginAsAdminAsync(_client);

        using var scope = _factory.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var demonstration = await profiles.FindByUsernameAsync("ada_vault");
        Assert.That(demonstration, Is.Not.Null);

        var response = await _client.GetAsync($"/Profiles/Details/{demonstration!.UserId}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("ada_vault"));
    }
}
