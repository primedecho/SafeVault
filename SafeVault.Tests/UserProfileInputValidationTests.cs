using System.ComponentModel.DataAnnotations;
using SafeVault.Web.Models;

namespace SafeVault.Tests;

public class UserProfileInputValidationTests
{
    [TestCase("abc")]
    [TestCase("User_01")]
    [TestCase("safe-vault")]
    [TestCase("A1_b-2")]
    public void Username_AcceptsValidValues(string username)
    {
        var input = ValidInput();
        input.Username = username;

        Assert.That(Validate(input), Is.Empty);
        Assert.That(input.Username, Is.EqualTo(username));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("ab")]
    [TestCase("abcdefghijklmnopqrstuvwxyz1234567")]
    [TestCase("user name")]
    [TestCase("user@name")]
    [TestCase("user.name")]
    [TestCase("<script>")]
    [TestCase("admin'--")]
    public void Username_RejectsInvalidValuesWithoutChangingInput(string? username)
    {
        var input = ValidInput();
        input.Username = username ?? string.Empty;

        var results = Validate(input);

        Assert.That(results, Is.Not.Empty);
        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Username))), Is.True);
        Assert.That(input.Username, Is.EqualTo(username ?? string.Empty));
    }

    [TestCase("user@example.com")]
    [TestCase("first.last@vault.example.org")]
    [TestCase("user+tag@example.co.uk")]
    public void Email_AcceptsValidValues(string email)
    {
        var input = ValidInput();
        input.Email = email;

        Assert.That(Validate(input), Is.Empty);
        Assert.That(input.Email, Is.EqualTo(email));
    }

    [TestCase(null)]
    [TestCase("")]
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
    public void Email_RejectsInvalidValuesWithoutChangingInput(string? email)
    {
        var input = ValidInput();
        input.Email = email ?? string.Empty;

        var results = Validate(input);

        Assert.That(results, Is.Not.Empty);
        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(UserProfileInput.Email))), Is.True);
        Assert.That(input.Email, Is.EqualTo(email ?? string.Empty));
    }

    [Test]
    public void Email_RejectsValuesLongerThanMaximum()
    {
        var input = ValidInput();
        input.Email = $"{new string('a', 243)}@example.com";

        Assert.That(input.Email.Length, Is.GreaterThan(UserProfileInput.EmailMaxLength));

        var results = Validate(input);

        Assert.That(results, Is.Not.Empty);
        Assert.That(input.Email.Length, Is.GreaterThan(UserProfileInput.EmailMaxLength));
    }

    [Test]
    public void RequiredFields_ProduceClearErrorMessages()
    {
        var input = new UserProfileInput();

        var results = Validate(input);
        var messages = results.Select(result => result.ErrorMessage).ToArray();

        Assert.That(messages, Does.Contain("Username is required."));
        Assert.That(messages, Does.Contain("Email address is required."));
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
