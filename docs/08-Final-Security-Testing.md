# Final security testing

This document records the security regression review of SafeVault performed on 27 December 2026. It lists the controls under test, how to reproduce the checks, the dependency review, and the actual results.

Passing tests show that the documented controls behaved as expected in this environment. They do not prove that SafeVault is completely secure, and they are not a production certification.

## Scope

The review extended the NUnit suite so that genuine audit findings and existing security controls have unit or integration coverage. Tests use isolated temporary SQLite databases and the local `WebApplicationFactory` host. They do not use the development databases under `App_Data`.

Covered areas:

- Server-side input validation
- SQL injection prevention against a real isolated SQLite database
- Safe rendering of untrusted content
- Anti-forgery protection
- Secure password storage
- Authentication success and failure
- Role-based authorization
- Resource ownership checks
- Unauthorized administrator access rejection
- Prevention of unauthorized role changes

## Test classes

| File | Kind | Purpose |
| --- | --- | --- |
| `TestInputValidation.cs` | Unit | Profile username and email validation |
| `TestAccountValidation.cs` | Unit | Registration, login, and search validation |
| `TestProfileAccess.cs` | Unit | Profile ownership rules |
| `TestDatabaseSecurity.cs` | Integration | Parameterized SQLite queries and injection-style input |
| `TestXssProtection.cs` | Integration | Encoded rendering of untrusted HTML |
| `TestAuthentication.cs` | Integration | Real registration, login, hashing, lockout, and logout |
| `TestAuthorization.cs` | Integration | Mocked-auth role checks and ownership |
| `TestSecurityAudit.cs` | Integration | Audit remediations, CSRF logout, return URL, and headers |
| `TestSecurityRegression.cs` | Integration | Additional regression coverage for the controls above |
| `ProfilePageTests.cs` | Integration | Profile form, anti-forgery, and search behavior |

Authentication tests use the real Identity pipeline. Authorization tests that isolate role checks use mocked authentication headers and do not replace the real login tests.

## Reproducible instructions

Prerequisites: .NET 10 SDK.

```powershell
dotnet restore SafeVault.sln
dotnet build SafeVault.sln -c Release
dotnet test SafeVault.sln
dotnet test SafeVault.sln -c Release
dotnet list SafeVault.sln package --vulnerable --include-transitive
```

The tests create and delete temporary database files. No administrator password or local `App_Data` database is required.

## Dependency review

Command:

```powershell
dotnet list SafeVault.sln package --vulnerable --include-transitive
```

Result on 27 December 2026:

- `SafeVault.Web` had no vulnerable packages.
- `SafeVault.Tests` had no vulnerable packages.

Direct application packages remain on the .NET 10.0.16 line, which is the latest 10.0 release currently published for those packages. Version 11 packages exist, but moving to .NET 11 would be a framework change and was not required to address a known vulnerability. No package versions were changed.

## Coverage of required controls

| Control | Verification |
| --- | --- |
| Server-side input validation | Invalid profile, registration, login, and search values are rejected without rewriting the submitted input |
| SQL injection prevention | Isolated SQLite searches treat payloads as literal usernames; demonstration rows remain unchanged |
| Safe rendering | Script and HTML payloads appear encoded in registration, profile, search, and details responses |
| Anti-forgery protection | Register, login, logout, profile, and search POST requests without a token are rejected |
| Secure password storage | The Identity database stores a hash, not the plaintext password |
| Authentication success and failure | Valid login issues the `SafeVault.Auth` cookie; invalid login returns a generic failure |
| Role-based authorization | Users open `/Dashboard`; administrators open `/Admin` |
| Resource ownership | Users can view or create only their own profile; search does not reveal another user's record |
| Unauthorized administrator access | A standard user requesting `/Admin` is redirected to the access-denied page |
| Unauthorized role changes | Registration and login ignore caller-supplied `Admin` values; provisioning does not elevate an existing non-admin account |

## Actual results

Debug test command:

```powershell
dotnet test SafeVault.sln --verbosity normal
```

```text
Test Run Successful.
Total tests: 139
     Passed: 139
 Total time: 13.3940 Seconds
```

Release build:

```powershell
dotnet build SafeVault.sln -c Release
```

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

Release test command:

```powershell
dotnet test SafeVault.sln -c Release --no-build --verbosity minimal
```

```text
Passed!  - Failed:     0, Passed:   139, Skipped:     0, Total:   139, Duration: 12 s
```

| Configuration | Passed | Failed | Skipped | Total |
| --- | --- | --- | --- | --- |
| Debug `dotnet test` | 139 | 0 | 0 | 139 |
| Release `dotnet test` | 139 | 0 | 0 | 139 |

No genuine test failures remained after the suite was extended. The Release build completed with no warnings or errors.

## Remaining limitations

- These tests exercise the current SafeVault code paths. They cannot prove the absence of undiscovered defects.
- Authorization tests that mock authentication do not replace the real login and cookie tests; both styles are included, but mocked headers are not a production authentication mechanism.
- Browser security headers and Razor encoding reduce common web risks. They are not a complete substitute for deployment hardening, TLS configuration, or operational monitoring.
- Registration still reports that a username or email is already taken. Login failures remain generic.
- A signed-in user who requests another profile by identifier receives access-denied feedback rather than the profile contents. That response still shows the request was rejected.
- Development mode can show detailed errors and uses local administrator provisioning. Production hosting must not enable Development.
- Dependency scanning reflects the advisory data available on 27 December 2026.
- Passing this suite does not certify SafeVault for production use.
