using System.ComponentModel.DataAnnotations;
using SafeVault.Web.Models;

namespace SafeVault.Tests;

/// <summary>
/// Security-focused input validation tests for the SafeVault profile form.
/// </summary>
public class TestInputValidation
{
    [TestCase("abc")]
    [TestCase("User_01")]
    [TestCase("safe-vault")]
    [TestCase("A1_b-2")]
    public void ValidUsername_IsAcceptedWithoutModification(string username)
    {
        var input = ValidInput();
        input.Username = username;

        Assert.That(Validate(input), Is.Empty);
        Assert.That(input.Username, Is.EqualTo(username));
    }

    [TestCase("user@example.com")]
    [TestCase("first.last@vault.example.org")]
    [TestCase("user+tag@example.co.uk")]
    public void ValidEmail_IsAcceptedWithoutModification(string email)
    {
        var input = ValidInput();
        input.Email = email;

        Assert.That(Validate(input), Is.Empty);
        Assert.That(input.Email, Is.EqualTo(email));
    }

    [Test]
    public void ValidUsernameAndEmail_AreAcceptedTogether()
    {
        var input = ValidInput();

        Assert.That(Validate(input), Is.Empty);
        Assert.That(input.Username, Is.EqualTo("vault_user"));
        Assert.That(input.Email, Is.EqualTo("vault.user@example.com"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void EmptyUsername_IsRejected(string? username)
    {
        var input = ValidInput();
        input.Username = username ?? string.Empty;

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Username))), Is.True);
        Assert.That(input.Username, Is.EqualTo(username ?? string.Empty));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void EmptyEmail_IsRejected(string? email)
    {
        var input = ValidInput();
        input.Email = email ?? string.Empty;

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Email))), Is.True);
        Assert.That(input.Email, Is.EqualTo(email ?? string.Empty));
    }

    [Test]
    public void EmptyRequiredFields_ProduceClearErrorMessages()
    {
        var results = Validate(new UserProfileInput());
        var messages = results.Select(result => result.ErrorMessage).ToArray();

        Assert.That(messages, Does.Contain("Username is required."));
        Assert.That(messages, Does.Contain("Email address is required."));
    }

    [TestCase("not-an-email")]
    [TestCase("missing-domain@")]
    [TestCase("@example.com")]
    [TestCase("user@localhost")]
    [TestCase("user@@example.com")]
    [TestCase("user name@example.com")]
    [TestCase("user@exam ple.com")]
    [TestCase(".user@example.com")]
    [TestCase("user.@example.com")]
    [TestCase("user@example.com.")]
    [TestCase("User <user@example.com>")]
    [TestCase("user@example..com")]
    public void InvalidEmailFormat_IsRejectedWithoutModification(string email)
    {
        var input = ValidInput();
        input.Email = email;

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Email))), Is.True);
        Assert.That(results.Select(result => result.ErrorMessage), Does.Contain("Enter a valid email address."));
        Assert.That(input.Email, Is.EqualTo(email));
    }

    [Test]
    public void ExcessivelyLongUsername_IsRejectedWithoutModification()
    {
        var input = ValidInput();
        input.Username = new string('a', UserProfileInput.UsernameMaxLength + 1);

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Username))), Is.True);
        Assert.That(input.Username.Length, Is.EqualTo(UserProfileInput.UsernameMaxLength + 1));
    }

    [Test]
    public void ExcessivelyLongEmail_IsRejectedWithoutModification()
    {
        var input = ValidInput();
        input.Email = $"{new string('a', 243)}@example.com";

        Assert.That(input.Email.Length, Is.GreaterThan(UserProfileInput.EmailMaxLength));

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Email))), Is.True);
        Assert.That(input.Email.Length, Is.GreaterThan(UserProfileInput.EmailMaxLength));
    }

    [TestCase("ab")]
    [TestCase("user name")]
    [TestCase("user@name")]
    [TestCase("user.name")]
    [TestCase("user!")]
    [TestCase("<script>")]
    [TestCase("admin'--")]
    [TestCase("user;DROP")]
    public void DisallowedUsernameCharacters_AreRejectedWithoutModification(string username)
    {
        var input = ValidInput();
        input.Username = username;

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Username))), Is.True);
        Assert.That(input.Username, Is.EqualTo(username));
    }

    [TestCase("<script>alert(1)</script>")]
    [TestCase("<img src=x onerror=alert(1)>")]
    [TestCase("<b>vault</b>")]
    public void HtmlAndScriptLikeUsernames_AreRejectedWithoutModification(string username)
    {
        var input = ValidInput();
        input.Username = username;

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Username))), Is.True);
        Assert.That(input.Username, Is.EqualTo(username));
    }

    [TestCase("user<script>@example.com")]
    [TestCase("<script>alert(1)</script>@example.com")]
    public void HtmlAndScriptLikeEmails_AreRejectedWithoutModification(string email)
    {
        var input = ValidInput();
        input.Email = email;

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Email))), Is.True);
        Assert.That(input.Email, Is.EqualTo(email));
    }

    private static UserProfileInput ValidInput() => new()
    {
        Username = "vault_user",
        Email = "vault.user@example.com"
    };

    private static List<ValidationResult> Validate(UserProfileInput input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return results;
    }
}
