using System.Net;
using System.Text.RegularExpressions;

namespace SafeVault.Tests;

public class ProfilePageTests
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
    public async Task Post_ValidProfile_PersistsAndDisplaysSubmittedValues()
    {
        var html = await PostProfileAsync("vault_user", "vault.user@example.com");

        Assert.That(html, Does.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("vault_user"));
        Assert.That(html, Does.Contain("vault.user@example.com"));
        Assert.That(html, Does.Contain("User ID"));

        var searchHtml = await PostSearchAsync("vault_user");
        Assert.That(searchHtml, Does.Contain("Profile found"));
        Assert.That(searchHtml, Does.Contain("vault.user@example.com"));
    }

    [Test]
    public async Task Post_DuplicateUsername_IsRejected()
    {
        await PostProfileAsync("vault_user", "vault.user@example.com");

        var html = await PostProfileAsync("vault_user", "other.user@example.com");

        Assert.That(html, Does.Not.Contain("Profile accepted"));
        Assert.That(html, Does.Contain("That username is already taken."));
        Assert.That(html, Does.Not.Contain("SqliteException"));
        Assert.That(html, Does.Not.Contain("Microsoft.Data.Sqlite"));
        Assert.That(html, Does.Not.Contain("Data Source="));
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

    [Test]
    public async Task Search_InjectionPayload_DoesNotReturnDemonstrationProfiles()
    {
        var html = await PostSearchAsync("' OR '1'='1");

        Assert.That(html, Does.Contain("No profile was found"));
        Assert.That(html, Does.Not.Contain("ada.lovelace@example.com"));
        Assert.That(html, Does.Not.Contain("Profile found"));
        Assert.That(html, Does.Contain("&#x27; OR &#x27;1&#x27;=&#x27;1"));
    }

    [Test]
    public async Task Get_DemonstrationProfileById_ReturnsStoredValues()
    {
        var searchHtml = await PostSearchAsync("ada_vault");
        var idMatch = Regex.Match(searchHtml, @"/Profiles/Details/(\d+)");
        Assert.That(idMatch.Success, Is.True);

        var response = await _client.GetAsync($"/Profiles/Details/{idMatch.Groups[1].Value}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("ada_vault"));
        Assert.That(html, Does.Contain("ada.lovelace@example.com"));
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

    private async Task<string> PostSearchAsync(string username)
    {
        var getResponse = await _client.GetAsync("/Profiles/Search");
        var getHtml = await getResponse.Content.ReadAsStringAsync();
        var token = ExtractAntiForgeryToken(getHtml);

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = username,
            ["__RequestVerificationToken"] = token
        });

        var postResponse = await _client.PostAsync("/Profiles/Search", content);
        Assert.That(postResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return await postResponse.Content.ReadAsStringAsync();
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
