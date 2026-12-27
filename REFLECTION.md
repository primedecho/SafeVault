# SafeVault reflection

This summary is based on the SafeVault stages completed in this repository, the defensive audit, the NUnit results, and the local verification recorded in the project documentation.

## 1. Potential vulnerabilities and genuine findings

The review considered SQL injection, XSS, CSRF, broken authentication, broken access control, privilege escalation, open redirects, missing security headers, and secret leakage.

Several of those risks were already prevented by earlier stages: profile queries were parameterized, Razor encoding was in place, forms used anti-forgery tokens, passwords were hashed by Identity, and dashboards required authentication or the Admin role.

The audit found three genuine issues:

1. Administrator provisioning could add the `Admin` role to an existing non-admin account that already used the configured administrator username.
2. Any signed-in user could submit `/Profile` with another username and store that profile.
3. HTTP responses omitted standard browser security headers.

Confirmation tests for those three issues failed before remediation, which showed they were real defects rather than hypothetical notes.

## 2. Security controls implemented

SafeVault now combines several controls:

- Server-side DataAnnotations and a stricter email check; invalid input is rejected rather than rewritten.
- Parameterized SQLite queries for create, retrieve, search, and demonstration inserts.
- Razor output encoding, with no `Html.Raw` rendering of user data.
- Anti-forgery tokens on state-changing POST forms.
- Identity password hashing, a 12-character complexity policy, generic login failures, and lockout after five failed attempts.
- Cookie settings for `HttpOnly`, `SameSite=Lax`, and `Secure` outside Development.
- Server-side `[Authorize]` and `RequireAdmin` checks, plus profile ownership rules.
- Registration that always assigns `User` and rejects the reserved administrator username.
- Local-only administrator provisioning from Development configuration and user secrets.
- Security headers, including a same-origin Content-Security-Policy.
- `.gitignore` rules that keep databases and secrets out of source control.

## 3. Corrections applied during debugging

Debugging produced both product fixes and test or environment corrections:

- Provisioning now skips elevation when the configured username already belongs to a non-admin account, and registration reserves that username.
- Non-admin users may create a profile only for their own account name.
- Responses now send `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, and Content-Security-Policy headers.
- Login accepts only local return URLs, including a later regression check for protocol-relative URLs.
- A duplicate-username page test originally failed because the page text mentioned SQLite; the assertion was changed to look for database-error leakage instead of the word itself.
- Administrator provisioning did not load user secrets until the project was rebuilt after `UserSecretsId` was added.
- The reserved-username test had to run on a factory without a pre-provisioned administrator. After reservation was added, the elevation test created the existing account through `UserManager` instead of the registration form.
- Empty Bootstrap validation alerts produced blank error boxes, so summaries use a class that stays hidden until errors exist.
- The Content-Security-Policy blocked Bootstrap’s `data:` URI menu icon. The mobile menu button now uses an inline SVG so the icon remains visible without weakening the policy.

## 4. Automated security testing

NUnit tests cover validation, parameterized queries, encoded rendering, anti-forgery protection, password hashing, login success and failure, lockout, role checks, ownership, reserved-username handling, return URLs, cookie flags, and security headers.

Authentication tests use the real Identity pipeline. Some authorization tests use mocked authentication headers and are documented as a test aid, not as a production sign-in method.

On 27 December 2026, `dotnet test SafeVault.sln` passed 139 tests with 0 failures. The Release build succeeded with no warnings, and Release tests also passed 139 tests. `dotnet list package --vulnerable --include-transitive` reported no vulnerable packages for either project.

## 5. How AI assistance contributed to development and debugging

SafeVault was developed with Grok Build, the AI coding assistant used in this workspace. GitHub commits for the completed stages include a Grok Build co-author trailer. Microsoft Copilot was not used.

The assistant helped draft Razor Pages, Identity configuration, parameterized repository methods, NUnit cases, and stage documentation. Those drafts were checked against the staged requirements: fictional data only, no committed secrets, server-side authorization, and preservation of existing protections.

AI output still needed verification. Tests caught the audit failures, the reserved-username fixture problem, and the earlier duplicate-username assertion mistake. Browser checks caught the empty validation boxes and the invisible mobile menu icon. Suggestions were accepted only after the application behavior and test results matched the intended control.

## 6. Lessons learned about secure application development

Secure defaults have to be present in more than one layer. Validation, parameterized SQL, encoding, authentication, and authorization each cover a different failure.

Hidden navigation is not access control. Direct requests to `/Admin` or another user’s profile must fail on the server.

A passing happy-path demo is not enough. Confirmation tests written to fail on a suspected defect are what turned the audit findings into verified corrections.

Local development settings can create production risks if they leak into source control or run outside Development. Administrator passwords, database files, and detailed errors need explicit boundaries.

Security work also includes usability. Users need clear validation and access-denied messages, and a hardening header such as Content-Security-Policy can break the interface if the page depends on blocked content.

Automated tests and local review reduce risk. They do not make a demonstration application production-certified.
