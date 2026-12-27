# Input validation

This document describes how the SafeVault user profile form validates input, why validation is enforced on the server, and how submitted values are displayed safely.

## Form fields

The profile form collects:

| Field | Purpose |
| --- | --- |
| Username | Public account identifier entered by the user |
| Email address | Contact address entered by the user |

The form is implemented as the Razor Page `SafeVault.Web/Pages/Profile.cshtml`. Bound values use the strongly typed model `SafeVault.Web.Models.UserProfileInput`.

## Validation rules

### Username

| Rule | Requirement |
| --- | --- |
| Required | A username must be supplied. |
| Minimum length | 3 characters |
| Maximum length | 32 characters |
| Allowed characters | ASCII letters (`A–Z`, `a–z`), digits (`0–9`), underscore (`_`), and hyphen (`-`) |

Usernames that contain spaces, punctuation, markup, or other special characters are rejected. Examples of rejected values include `ab`, `user name`, `user@name`, and `<script>`.

### Email address

| Rule | Requirement |
| --- | --- |
| Required | An email address must be supplied. |
| Format | The value must be a complete address with a local part, `@`, and a domain that contains a dot. |
| Maximum length | 254 characters |
| Additional checks | Whitespace, display-name forms such as `User <user@example.com>`, consecutive dots, and leading or trailing dots are rejected. |

Examples of accepted values include `user@example.com` and `first.last@vault.example.org`. Examples of rejected values include `not-an-email`, `user@localhost`, and `user name@example.com`.

## Server-side validation

Server-side validation is the security boundary. The application does not trust the browser.

`UserProfileInput` uses DataAnnotations:

- `[Required]` for mandatory fields
- `[StringLength]` for minimum and maximum lengths
- `[RegularExpression]` for the username character whitelist
- `[EmailAddress]` plus `[StrictEmailAddress]` for email format

When the form is posted, `ProfileModel.OnPost` checks `ModelState.IsValid`. If any rule fails, the page is redisplayed with validation messages and the originally submitted values. Invalid usernames and email addresses are rejected. The application does not strip special characters or otherwise rewrite a value in an attempt to make it valid.

Client-side validation is enabled with jQuery Unobtrusive Validation and provides immediate feedback. Those checks can be bypassed, so they are not treated as a security control.

## Anti-forgery protection

The profile form uses `method="post"`. ASP.NET Core Razor Pages form tag helpers emit an anti-forgery token automatically. POST requests without a valid token are rejected. This protects state-changing form submissions from cross-site request forgery.

## Output encoding

Razor encodes values rendered with `@` expressions by default. After a successful submission, the accepted username and email address are displayed with:

```cshtml
@Model.AcceptedProfile.Username
@Model.AcceptedProfile.Email
```

If validation fails, the input tag helpers redisplay the submitted values in the form fields. Those values are also HTML-encoded. The application does not use `Html.Raw` for user-provided data.

Output encoding protects displayed content. It does not replace validation. Both controls are required: invalid input is rejected first, and any user-provided value that is later rendered is encoded.

## What this design avoids

- Relying only on client-side validation
- Removing or replacing special characters instead of rejecting invalid input
- Changing a valid username or email address after it has been accepted
- Rendering user-provided data without encoding

## How to verify

```powershell
dotnet test SafeVault.sln
dotnet run --project SafeVault.Web
```

Open `/Profile`, submit valid and invalid values, and confirm that invalid input is rejected, valid input is preserved, and accepted values appear as encoded text.
