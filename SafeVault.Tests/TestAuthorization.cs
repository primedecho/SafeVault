using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Web.Data;
using SafeVault.Web.Security;

namespace SafeVault.Tests;

/// <summary>
/// Authorization tests that use mocked authentication headers.
/// These tests do not register or log in through Identity.
/// </summary>
public class TestAuthorization
{
    private SafeVaultAuthorizationFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new SafeVaultAuthorizationFactory();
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

    [TestCase("/Dashboard")]
    [TestCase("/Admin")]
    [TestCase("/Profile")]
    [TestCase("/Profiles/Search")]
    [TestCase("/Profiles/Details/1")]
    public async Task UnauthenticatedAccess_ToProtectedPages_RedirectsToLogin(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Contain("/Account/Login"));
    }

    [Test]
    public async Task StandardUser_CanOpenUserDashboard()
    {
        AuthorizationTestHelper.SignInAsUser(_client, "mock_user");

        var response = await _client.GetAsync("/Dashboard");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("User dashboard"));
        Assert.That(html, Does.Contain("mock_user"));
    }

    [Test]
    public async Task StandardUser_IsDeniedAdminDashboard()
    {
        AuthorizationTestHelper.SignInAsUser(_client, "mock_user");

        var response = await _client.GetAsync("/Admin");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Contain("/Account/AccessDenied"));

        var denied = await _client.GetAsync("/Account/AccessDenied");
        var deniedHtml = await denied.Content.ReadAsStringAsync();
        Assert.That(denied.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(deniedHtml, Does.Contain("Access denied"));
        Assert.That(deniedHtml, Does.Contain("You do not have permission to view this page."));
    }

    [Test]
    public async Task Administrator_CanOpenAdminDashboard()
    {
        AuthorizationTestHelper.SignInAsAdmin(_client);

        var dashboard = await _client.GetAsync("/Dashboard");
        var admin = await _client.GetAsync("/Admin");
        var adminHtml = await admin.Content.ReadAsStringAsync();

        Assert.That(dashboard.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(admin.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(adminHtml, Does.Contain("Admin dashboard"));
        Assert.That(adminHtml, Does.Contain("mock_admin"));
    }

    [Test]
    public async Task UserRoleHeader_CannotGrantAdminAccess()
    {
        AuthorizationTestHelper.SignInAs(_client, "mock_user", AppRoles.User);

        var response = await _client.GetAsync("/Admin");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location?.OriginalString, Does.Contain("/Account/AccessDenied"));
    }

    [Test]
    public async Task User_CannotViewAnotherUsersProfile()
    {
        await CreateProfileAsync("mock_owner", "mock.owner@example.com");
        AuthorizationTestHelper.SignInAsUser(_client, "mock_owner");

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
        await CreateProfileAsync("mock_owner", "mock.owner@example.com");
        AuthorizationTestHelper.SignInAsUser(_client, "mock_owner");

        using var scope = _factory.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var own = await profiles.FindByUsernameAsync("mock_owner");
        Assert.That(own, Is.Not.Null);

        var response = await _client.GetAsync($"/Profiles/Details/{own!.UserId}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("mock_owner"));
        Assert.That(html, Does.Contain("mock.owner@example.com"));
    }

    [Test]
    public async Task Admin_CanViewAnotherUsersProfile()
    {
        AuthorizationTestHelper.SignInAsAdmin(_client);

        using var scope = _factory.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var demonstration = await profiles.FindByUsernameAsync("ada_vault");
        Assert.That(demonstration, Is.Not.Null);

        var response = await _client.GetAsync($"/Profiles/Details/{demonstration!.UserId}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("ada_vault"));
    }

    private async Task CreateProfileAsync(string username, string email)
    {
        using var scope = _factory.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var result = await profiles.CreateAsync(username, email);
        Assert.That(result.DuplicateUsername, Is.False);
        Assert.That(result.Profile, Is.Not.Null);
    }
}
