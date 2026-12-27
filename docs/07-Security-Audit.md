# Security audit

This document records a defensive review of SafeVault performed on 27 December 2026. Testing used only the local application host and isolated temporary SQLite databases. No production systems were targeted.

The review covered application code, database operations, forms, authentication, authorization, configuration, and dependencies. Issues that were already prevented are listed with the existing control and the test that verified it. Genuine findings were corrected and retested.

## Scope

Reviewed components:

- `SafeVault.Web` Razor Pages, Identity configuration, and startup pipeline
- Profile repository and schema SQL
- Registration, login, logout, dashboards, and profile pages
- Role provisioning and ownership checks
- NuGet packages and bundled client libraries

Verification command:

```powershell
dotnet test SafeVault.sln --verbosity normal
```

## Genuine findings and corrections

### 1. Administrator provisioning could elevate an existing account

- **Vulnerability:** Privilege escalation. If the configured administrator username already belonged to a normal account, startup provisioning added the `Admin` role to that account.
- **Affected component:** `SafeVault.Web/Data/IdentityRoleInitializer.cs`
- **Root cause:** `ProvisionAdministratorAsync` looked up the configured username and, when the account already existed, granted `Admin` without confirming that the account had been created by provisioning.
- **Potential impact:** A user who obtained the reserved administrator username before provisioning ran could later receive administrator access.
- **Applied correction:** Provisioning now skips elevation when the username already belongs to a non-admin account. Registration also rejects the configured administrator username.
- **Verification test:** `ExistingAccount_IsNotElevatedToAdminByProvisioning` and `Registration_RejectsReservedAdministratorUsername` in `SafeVault.Tests/TestSecurityAudit.cs`

### 2. Authenticated users could create profiles for other usernames

- **Vulnerability:** Broken access control. Any signed-in user could submit `/Profile` with another person's username and store that profile.
- **Affected component:** `SafeVault.Web/Pages/Profile.cshtml.cs`
- **Root cause:** The create handler required authentication and server-side input validation, but it did not check that the submitted username belonged to the current account.
- **Potential impact:** A standard user could squat unused usernames or write profile records they did not own.
- **Applied correction:** Non-admin users may create a profile only when the submitted username matches their signed-in account name. Administrators may still create profile records.
- **Verification test:** `User_CannotCreateProfileForAnotherUsername`

### 3. Responses omitted browser security headers

- **Vulnerability:** Insecure configuration. HTTP responses did not set standard browser hardening headers.
- **Affected component:** `SafeVault.Web/Program.cs`
- **Root cause:** The request pipeline enabled HTTPS redirection and authentication, but it did not add content-type, framing, referrer, or content-security headers.
- **Potential impact:** Browsers had fewer built-in protections against MIME sniffing, clickjacking, and unexpected content sources.
- **Applied correction:** Responses now include `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, and a same-origin Content-Security-Policy with `frame-ancestors 'none'`.
- **Verification test:** `Responses_IncludeBrowserSecurityHeaders`

## Protections already in place

These areas were reviewed and found to be already protected. No vulnerable production code was added to demonstrate them.

### SQL injection

`SqliteUserProfileRepository` binds every caller-supplied value with SQLite parameters. Demonstration inserts in `SqliteDatabaseInitializer` are also parameterized. Schema SQL in `database.sql` contains no user input.

Verified by `TestDatabaseSecurity` and `ProfilePageTests.Search_InjectionPayload_DoesNotReturnDemonstrationProfiles`. Injection-style usernames are stored or rejected as literal values, demonstration rows remain unchanged, and `UserProfiles` is not dropped.

### Cross-site scripting and unsafe rendering

Razor Pages encode `@` output by default. Application views do not use `Html.Raw`. Search not-found messages, rejected form values, and stored profile fields are rendered through encoded expressions.

Verified by `TestXssProtection`, including script and HTML payloads in rejected usernames, search messages, and stored profile details.

### Cross-site request forgery

Profile, search, register, login, and logout use POST forms. Razor Pages form tag helpers emit anti-forgery tokens, and requests without a valid token are rejected. The authentication cookie uses `SameSite=Lax`.

Verified by `ProfilePageTests.Post_WithoutAntiForgeryToken_IsRejected`, `TestAuthentication.Login_WithoutAntiForgeryToken_IsRejected`, and `Logout_WithoutAntiForgeryToken_IsRejected`.

### Broken access control on protected routes

`/Dashboard`, `/Profile`, `/Profiles/Search`, and `/Profiles/Details/{id}` require authentication. `/Admin` requires the `RequireAdmin` policy. Unauthenticated requests are redirected to login. Authenticated users without the required role are redirected to the access-denied page. Direct URL entry is authorized on the server.

Profile details and search also apply `ProfileAccess`: a standard user may view only a profile whose username matches their account; administrators may view any profile.

Verified by `TestAuthorization`.

### Unauthorized role assignment

Registration always assigns the `User` role. The form does not bind a caller-supplied role. Ordinary users cannot grant themselves `Admin`.

Verified by `TestAuthentication.NewlyRegisteredAccount_ReceivesUserRoleOnly` and `Registration_IgnoresCallerSuppliedAdminRole`.

### Insecure password handling

Passwords are accepted only through Identity, hashed with the Identity password hasher, and never stored or rendered in plaintext. Registration enforces length and complexity rules. Login failures return the generic message `Invalid login attempt.` Repeated failures trigger lockout.

Verified by `TestAuthentication`, including hash inspection of the isolated Identity database.

### Sensitive information exposure

Database exceptions are logged server-side and replaced with generic user messages. Duplicate username handling does not return SQLite errors. Local database files, user secrets, and the administrator password are excluded from source control. Administrator provisioning reads the password from local configuration and runs only in Development.

Verified by `ProfilePageTests.Post_DuplicateUsername_IsRejected` and the existing Identity authentication tests.

### Missing server-side validation

Profile, search, registration, and login models use DataAnnotations. Page handlers check `ModelState` before persistence or sign-in. Client-side checks are optional and are not trusted.

Verified by `TestInputValidation`, `ProfilePageTests`, and `TestAuthentication` invalid-registration cases.

### Login return URL

Successful login redirects to `ReturnUrl` only when `Url.IsLocalUrl` accepts the value. Otherwise the user is sent to the dashboard.

Verified by `Login_ExternalReturnUrl_DoesNotRedirectOffSite`.

### Vulnerable dependencies

`dotnet list package --vulnerable --include-transitive` reported no vulnerable NuGet packages for `SafeVault.Web` or `SafeVault.Tests`. Direct packages are on the .NET 10.0.16 line. Bundled client libraries are jQuery 3.7.1, jQuery Validation 1.21.0, and Bootstrap 5.3.3.

## Actual results

Initial confirmation tests, run before remediation, failed for administrator elevation, cross-account profile creation, and missing security headers. Login return-URL handling and logout anti-forgery checks already passed.

After remediation:

```text
Test Run Successful.
Total tests: 111
     Passed: 111
 Total time: 10.8479 Seconds
```

| Outcome | Count |
| --- | --- |
| Passed | 111 |
| Failed | 0 |
| Skipped | 0 |

The remediated findings were retested successfully, and the earlier injection, XSS, authentication, and authorization tests continued to pass.
