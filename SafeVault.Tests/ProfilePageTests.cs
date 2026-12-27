using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SafeVault.Tests;

public class ProfilePageTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task Get_ProfileForm_IncludesFieldsAndAntiForgeryToken()
    {
        var response = await _client.GetAsync("/Profile");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("name=\"Input.Username\""));
        Assert.That(html, Does.Contain("name=\"Input.Email\""));
        Assert.That(html, Does.Contain("Submit"));
        Assert.That(html, Does.Contain("__RequestVerificationToken"));
        Assert.That(html, Does.Contain("data-val-required"));
    }

    [Test]
    public async Task Post_WithoutAntiForgeryToken_IsRejected()
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "vault_user",
            ["Input.Email"] = "vault.user@example.com"
        });

        var response = await _client.PostAsync("/Profile", content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Post_ValidProfile_DisplaysSubmittedValues()
    {
        var html = await PostProfileAsync("vault_user", "vault.user@example.com");

        Assert.That(html, Does.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("vault_user"));
        Assert.That(html, Does.Contain("vault.user@example.com"));
    }

    [Test]
    public async Task Post_InvalidUsername_IsRejectedAndOriginalValueIsPreservedAndEncoded()
    {
        const string invalidUsername = "<script>alert(1)</script>";

        var html = await PostProfileAsync(invalidUsername, "vault.user@example.com");

        Assert.That(html, Does.Not.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("Username may contain only letters, digits, underscores, and hyphens."));
        Assert.That(html, Does.Contain("&lt;script&gt;alert(1)&lt;/script&gt;"));
        Assert.That(html, Does.Not.Contain("<script>alert(1)</script>"));
    }

    [Test]
    public async Task Post_InvalidEmail_IsRejectedAndOriginalValueIsPreserved()
    {
        var html = await PostProfileAsync("vault_user", "not-an-email");

        Assert.That(html, Does.Not.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("Enter a valid email address."));
        Assert.That(html, Does.Contain("value=\"not-an-email\""));
        Assert.That(html, Does.Contain("value=\"vault_user\""));
    }

    private async Task<string> PostProfileAsync(string username, string email)
    {
        var getResponse = await _client.GetAsync("/Profile");
        var getHtml = await getResponse.Content.ReadAsStringAsync();
        var token = ExtractAntiForgeryToken(getHtml);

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

    private static string ExtractAntiForgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");

        Assert.That(match.Success, Is.True, "The profile form must include an anti-forgery token.");
        return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
    }
}
