# SafeVault Coursera submission

## Final project title

SafeVault: secure ASP.NET Core authentication, authorization, and defensive coding

## Public GitHub repository

Verified public repository: [https://github.com/primedecho/SafeVault](https://github.com/primedecho/SafeVault)

The public `main` branch contains the completed stages from project initialization through interface polish. Local database files under `App_Data` and administrator passwords are excluded from source control.

## Copy-ready reflective summary

SafeVault is an ASP.NET Core Razor Pages demonstration that stores only fictional profile data. The project implemented server-side validation, parameterized SQLite queries, Razor output encoding, anti-forgery protection, ASP.NET Core Identity hashing and lockout, cookie authentication, and User/Admin role checks with profile ownership rules.

A defensive review found three genuine issues: administrator provisioning could elevate an existing non-admin account, signed-in users could create profiles for other usernames, and responses lacked browser security headers. Those defects were corrected and covered by tests. Additional debugging fixed user-secret loading, isolated audit fixtures, empty validation summaries, and a Content-Security-Policy conflict that hid the mobile menu icon.

On 27 December 2026 the NUnit suite passed 139 tests in Debug and Release, the Release build completed with no warnings, and the NuGet vulnerability scan reported no vulnerable packages. Development used Grok Build as the AI coding assistant; suggestions were accepted only after tests and local checks confirmed the behavior. Microsoft Copilot was not used. The passing suite shows the documented controls worked in this environment and does not certify SafeVault for production use.

## Mapping of the six grading criteria

| Criterion | What reviewers can verify | Code | Documentation |
| --- | --- | --- | --- |
| 1. Secure coding: validation, SQL injection prevention, and XSS prevention | Invalid usernames and emails are rejected; SQL payloads are treated as literals; rendered HTML encodes untrusted values | `SafeVault.Web/Models/UserProfileInput.cs`, `SafeVault.Web/Validation/StrictEmailAddressAttribute.cs`, `SafeVault.Web/Data/SqliteUserProfileRepository.cs`, `SafeVault.Web/Pages/Profile.cshtml` | `README.md` sections on input validation, SQL injection prevention, and XSS prevention; `docs/01-Input-Validation.md`; `docs/02-SQL-Injection-Prevention.md` |
| 2. Authentication and authorization with RBAC | Registration hashes passwords; login failures are generic; `/Dashboard` requires sign-in; `/Admin` requires Admin; users see only their own profiles | `SafeVault.Web/Program.cs`, `SafeVault.Web/Pages/Account/Register.cshtml.cs`, `SafeVault.Web/Pages/Account/Login.cshtml.cs`, `SafeVault.Web/Pages/Admin/Index.cshtml.cs`, `SafeVault.Web/Security/ProfileAccess.cs` | `README.md` sections on authentication, authorization, and role permissions; `docs/04-Authentication.md`; `docs/05-Role-Based-Authorization.md` |
| 3. Debugging and remediation of security issues | Audit findings and later interface defects were reproduced, corrected, and retested | `SafeVault.Web/Data/IdentityRoleInitializer.cs`, `SafeVault.Web/Pages/Profile.cshtml.cs`, `SafeVault.Web/Program.cs`, `SafeVault.Web/Pages/Shared/_Layout.cshtml` | `docs/07-Security-Audit.md`; `REFLECTION.md` sections 1 and 3 |
| 4. Automated security testing | NUnit covers validation, injection, XSS, CSRF, authentication, authorization, and regression cases; 139 tests passed | `SafeVault.Tests/TestInputValidation.cs`, `TestDatabaseSecurity.cs`, `TestXssProtection.cs`, `TestAuthentication.cs`, `TestAuthorization.cs`, `TestSecurityAudit.cs`, `TestSecurityRegression.cs` | `README.md` testing sections; `docs/03-Initial-Security-Tests.md`; `docs/06-Authentication-Tests.md`; `docs/08-Final-Security-Testing.md` |
| 5. Public GitHub repository without secrets or local databases | The repository is public, includes `.gitignore`, and does not contain `App_Data` databases or administrator passwords | `.gitignore`, `SafeVault.Web/appsettings.Development.json` (username and email only) | `README.md` database, secrets, and demonstration-account sections |
| 6. Documentation and reflective summary | README, reflection, and this submission describe the implementation, results, AI assistance, and limitations | `README.md`, `REFLECTION.md`, `submission/Submission.md` | Same files |

## Repository verification notes

Checked on 27 December 2026:

- GitHub reports `primedecho/SafeVault` as a public repository on `main`.
- Public history includes initialization, validation, SQLite persistence, security tests, Identity authentication, RBAC, authentication tests, the security audit, regression testing, and interface polish.
- Tracked files include the solution, web project, test project, `database.sql`, docs, and `.gitignore`.
- Tracked files do not include `*.db` files, `App_Data/`, or `secrets.json`.
- Local databases exist only on the development machine and remain ignored.
