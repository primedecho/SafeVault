using System.ComponentModel.DataAnnotations;
using SafeVault.Web.Models;

namespace SafeVault.Tests;

/// <summary>
/// Unit tests for server-side registration, login, and search validation.
/// </summary>
public class TestAccountValidation
{
    [Test]
    public void ValidRegistration_IsAccepted()
    {
        Assert.That(Validate(ValidRegistration()), Is.Empty);
    }

    [Test]
    public void Registration_EmptyFields_AreRejected()
    {
        var messages = Validate(new RegisterInput()).Select(result => result.ErrorMessage).ToArray();

        Assert.That(messages, Does.Contain("Username is required."));
        Assert.That(messages, Does.Contain("Email address is required."));
        Assert.That(messages, Does.Contain("Password is required."));
        Assert.That(messages, Does.Contain("Confirm the password."));
    }

    [Test]
    public void Registration_ShortPassword_IsRejectedWithoutModification()
    {
        var input = ValidRegistration();
        input.Password = "Short1!";
        input.ConfirmPassword = "Short1!";

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(RegisterInput.Password))), Is.True);
        Assert.That(input.Password, Is.EqualTo("Short1!"));
    }

    [Test]
    public void Registration_PasswordMismatch_IsRejected()
    {
        var input = ValidRegistration();
        input.ConfirmPassword = "Vault!User9999";

        var messages = Validate(input).Select(result => result.ErrorMessage);

        Assert.That(messages, Does.Contain("The password and confirmation password do not match."));
    }

    [TestCase("<script>alert(1)</script>")]
    [TestCase("admin'--")]
    public void Registration_UnsafeUsername_IsRejectedWithoutModification(string username)
    {
        var input = ValidRegistration();
        input.Username = username;

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(RegisterInput.Username))), Is.True);
        Assert.That(input.Username, Is.EqualTo(username));
    }

    [Test]
    public void Login_EmptyCredentials_AreRejected()
    {
        var messages = Validate(new LoginInput()).Select(result => result.ErrorMessage).ToArray();

        Assert.That(messages, Does.Contain("Username is required."));
        Assert.That(messages, Does.Contain("Password is required."));
    }

    [Test]
    public void Login_OverlongUsername_IsRejectedWithoutModification()
    {
        var input = new LoginInput
        {
            Username = new string('a', UserProfileInput.UsernameMaxLength + 1),
            Password = "Vault!User1234"
        };

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(LoginInput.Username))), Is.True);
        Assert.That(input.Username.Length, Is.EqualTo(UserProfileInput.UsernameMaxLength + 1));
    }

    [Test]
    public void Search_EmptyUsername_IsRejected()
    {
        var messages = Validate(new ProfileSearchInput()).Select(result => result.ErrorMessage);

        Assert.That(messages, Does.Contain("Username is required."));
    }

    [Test]
    public void Search_OverlongUsername_IsRejectedWithoutModification()
    {
        var input = new ProfileSearchInput
        {
            Username = new string('a', UserProfileInput.UsernameMaxLength + 1)
        };

        var results = Validate(input);

        Assert.That(results.Any(result => result.MemberNames.Contains(nameof(ProfileSearchInput.Username))), Is.True);
        Assert.That(input.Username.Length, Is.EqualTo(UserProfileInput.UsernameMaxLength + 1));
    }

    private static RegisterInput ValidRegistration() => new()
    {
        Username = "vault_user",
        Email = "vault.user@example.com",
        Password = "Vault!User1234",
        ConfirmPassword = "Vault!User1234"
    };

    private static List<ValidationResult> Validate(object input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return results;
    }
}
