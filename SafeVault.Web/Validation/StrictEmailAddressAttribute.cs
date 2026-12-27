using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SafeVault.Web.Models;

namespace SafeVault.Web.Validation;

/// <summary>
/// Server-side email checks that go beyond the built-in <see cref="EmailAddressAttribute"/>.
/// Invalid addresses are rejected; the submitted value is not rewritten.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class StrictEmailAddressAttribute : ValidationAttribute, IClientModelValidator
{
    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is not string email)
        {
            return false;
        }

        // Required and StringLength handle empty and over-length values.
        if (email.Length == 0)
        {
            return true;
        }

        if (email.Length > UserProfileInput.EmailMaxLength)
        {
            return false;
        }

        if (email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        if (email.Contains('<', StringComparison.Ordinal) || email.Contains('>', StringComparison.Ordinal))
        {
            return false;
        }

        if (!MailAddress.TryCreate(email, out var parsed))
        {
            return false;
        }

        // Reject display-name forms such as "User <user@example.com>".
        if (!string.Equals(parsed.Address, email, StringComparison.Ordinal))
        {
            return false;
        }

        var separatorIndex = email.LastIndexOf('@');
        if (separatorIndex <= 0 || separatorIndex != email.IndexOf('@') || separatorIndex == email.Length - 1)
        {
            return false;
        }

        var localPart = email[..separatorIndex];
        var domain = email[(separatorIndex + 1)..];

        if (localPart.StartsWith('.') || localPart.EndsWith('.') || localPart.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        if (!domain.Contains('.', StringComparison.Ordinal) ||
            domain.StartsWith('.') ||
            domain.EndsWith('.') ||
            domain.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        return true;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        MergeAttribute(context.Attributes, "data-val", "true");
        MergeAttribute(
            context.Attributes,
            "data-val-strictemail",
            ErrorMessage ?? "Enter a valid email address.");
    }

    private static void MergeAttribute(IDictionary<string, string> attributes, string key, string value)
    {
        if (!attributes.ContainsKey(key))
        {
            attributes.Add(key, value);
        }
    }
}
