using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Web.Data;

namespace SafeVault.Tests;

/// <summary>
/// Rendered-output tests that verify Razor encoding of untrusted content.
/// These tests inspect HTML responses rather than validation attributes alone.
/// </summary>
public class TestXssProtection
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
        AuthTestHelper.LoginAsAdminAsync(_client).GetAwaiter().GetResult();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task ProfileForm_ScriptUsername_IsRejectedAndEncodedInRenderedHtml()
    {
        const string payload = "<script>alert(1)</script>";

        var html = await PostProfileAsync(payload, "vault.user@example.com");

        Assert.That(html, Does.Not.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("&lt;script&gt;alert(1)&lt;/script&gt;"));
        Assert.That(html, Does.Not.Contain(payload));
        AssertNoExecutablePayload(html, payload);
    }

    [Test]
    public async Task ProfileForm_ImageOnErrorUsername_IsRejectedAndEncodedInRenderedHtml()
    {
        const string payload = "<img src=x onerror=alert(1)>";

        var html = await PostProfileAsync(payload, "vault.user@example.com");

        Assert.That(html, Does.Not.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("&lt;img src=x onerror=alert(1)&gt;"));
        Assert.That(html, Does.Not.Contain(payload));
        AssertNoExecutablePayload(html, payload);
    }

    [Test]
    public async Task Search_ScriptUsername_IsEncodedInNotFoundMessage()
    {
        const string payload = "<script>alert(1)</script>";

        var html = await PostSearchAsync(payload);

        Assert.That(html, Does.Contain("No profile was found"));
        Assert.That(html, Does.Contain("&lt;script&gt;alert(1)&lt;/script&gt;"));
        Assert.That(html, Does.Not.Contain(payload));
        AssertNoExecutablePayload(html, payload);
    }

    [Test]
    public async Task Search_HtmlUsername_IsEncodedInNotFoundMessage()
    {
        const string payload = "<b>ada_vault</b>";

        var html = await PostSearchAsync(payload);

        Assert.That(html, Does.Contain("No profile was found"));
        Assert.That(html, Does.Contain("&lt;b&gt;ada_vault&lt;/b&gt;"));
        Assert.That(html, Does.Not.Contain(payload));
    }

    [Test]
    public async Task DetailsPage_StoredHtmlAndScriptContent_IsEncodedWhenRendered()
    {
        const string username = "<script>xss</script>";
        const string email = "xss.user@example.com";

        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var created = await repository.CreateAsync(username, email);

        Assert.That(created.Succeeded, Is.True);

        var response = await _client.GetAsync($"/Profiles/Details/{created.Profile!.UserId}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("&lt;script&gt;xss&lt;/script&gt;"));
        Assert.That(html, Does.Contain(email));
        Assert.That(html, Does.Not.Contain(username));
        AssertNoExecutablePayload(html, username);
    }

    [Test]
    public async Task SearchFoundPage_StoredHtmlUsername_IsEncodedWhenRendered()
    {
        const string username = "<b>stored</b>";

        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var created = await repository.CreateAsync(username, "stored.user@example.com");

        Assert.That(created.Succeeded, Is.True);

        var html = await PostSearchAsync(username);

        Assert.That(html, Does.Contain("Profile found"));
        Assert.That(html, Does.Contain("&lt;b&gt;stored&lt;/b&gt;"));
        Assert.That(html, Does.Not.Contain(username));
    }

    [Test]
    public async Task AcceptedProfilePage_EncodesValidSubmittedValues()
    {
        var html = await PostProfileAsync("vault_user", "vault.user@example.com");

        Assert.That(html, Does.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("vault_user"));
        Assert.That(html, Does.Contain("vault.user@example.com"));
        Assert.That(html, Does.Not.Contain("<script>alert(1)</script>"));
    }

    private async Task<string> PostProfileAsync(string username, string email)
    {
        var getResponse = await _client.GetAsync("/Profile");
        var token = ExtractAntiForgeryToken(await getResponse.Content.ReadAsStringAsync());

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = username,
            ["Input.Email"] = email,
            ["__RequestVerificationToken"] = token
        });

        var postResponse = await _client.PostAsync("/Profile", content);
        Assert.That(postResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return await postResponse.Content.ReadAsStringAsync();
    }

    private async Task<string> PostSearchAsync(string username)
    {
        var getResponse = await _client.GetAsync("/Profiles/Search");
        var token = ExtractAntiForgeryToken(await getResponse.Content.ReadAsStringAsync());

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = username,
            ["__RequestVerificationToken"] = token
        });

        var postResponse = await _client.PostAsync("/Profiles/Search", content);
        Assert.That(postResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return await postResponse.Content.ReadAsStringAsync();
    }

    private static void AssertNoExecutablePayload(string html, string payload)
    {
        Assert.That(html, Does.Not.Contain(payload));
        Assert.That(html, Does.Not.Contain("<script>alert(1)</script>"));
        Assert.That(html, Does.Not.Contain("<script>xss</script>"));
        Assert.That(html, Does.Not.Contain("onerror=alert(1)>"));
    }

    private static string ExtractAntiForgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");

        Assert.That(match.Success, Is.True, "The form must include an anti-forgery token.");
        return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
    }
}
