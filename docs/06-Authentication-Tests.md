# Authentication and authorization tests

This document describes the NUnit integration tests that verify SafeVault authentication and role-based authorization, and records the results of the test run performed on 27 December 2026.

## Scope

The tests use ASP.NET Core integration testing with `WebApplicationFactory<Program>`. Each fixture creates isolated accounts and temporary SQLite databases. The suite does not use the local development databases under `App_Data`.

Authentication and authorization are tested separately:

- Authentication tests exercise the real registration, login, logout, password hashing, and cookie session pipeline.
- Authorization tests replace the default authentication scheme with `TestAuthHandler`. Those tests send mocked user and role headers and do not call the login page.

## Test support

| File | Purpose |
| --- | --- |
| `SafeVault.Tests/SafeVaultWebApplicationFactory.cs` | Real Identity host with temporary profile and Identity databases |
| `SafeVault.Tests/SafeVaultAuthorizationFactory.cs` | Host with mocked authentication and a separate temporary database |
| `SafeVault.Tests/TestAuthHandler.cs` | Builds a claims principal from `X-Test-User` and `X-Test-Role` |
| `SafeVault.Tests/AuthTestHelper.cs` | Anti-forgery, registration, and login helpers for real authentication tests |
| `SafeVault.Tests/AuthorizationTestHelper.cs` | Adds or removes mocked authentication headers |
| `SafeVault.Tests/TestAuthentication.cs` | Real authentication integration tests |
| `SafeVault.Tests/TestAuthorization.cs` | Authorization tests that use mocked authentication |

## Authentication tests

`TestAuthentication` posts to the real Razor Pages forms with anti-forgery tokens and `AllowAutoRedirect = false`.

| Scenario | Expected result |
| --- | --- |
| Successful registration | HTTP redirect to `/Dashboard`, user signed in, password stored as a hash |
| Empty registration fields | HTTP 200, required-field messages, account not created |
| Invalid email address | HTTP 200, `Enter a valid email address.`, account not created |
| Weak password | HTTP 200, account not created |
| Password confirmation mismatch | HTTP 200, mismatch message, account not created |
| Duplicate username | HTTP 200, account not created a second time |
| Successful login | HTTP redirect to `/Dashboard`, `SafeVault.Auth` cookie issued, dashboard opens |
| Invalid password or unknown user | HTTP 200, generic `Invalid login attempt.`, no authentication cookie |
| Repeated failed logins | Account locks, generic failure message remains |
| Password hashing | Stored value is not the plaintext password and matches the Identity hash format |
| Logout | Authentication cookie cleared; `/Dashboard` then redirects to `/Account/Login` |
| Caller-supplied `Admin` role during registration | Account receives only the `User` role |

Registration and login helpers create fictional accounts such as `vault_user` and `sneaky_user` in the temporary Identity database for that test.

## Authorization tests

`TestAuthorization` uses `SafeVaultAuthorizationFactory` and mocked authentication. Unauthenticated requests omit the test headers. Standard users send role `User`. Administrators send role `Admin`.

| Scenario | Expected result |
| --- | --- |
| Public home, register, and login pages | HTTP 200 |
| Unauthenticated `/Dashboard`, `/Admin`, `/Profile`, `/Profiles/Search`, `/Profiles/Details/1` | Redirect to `/Account/Login` |
| Standard user opens `/Dashboard` | HTTP 200, user dashboard content |
| Standard user opens `/Admin` | Redirect to `/Account/AccessDenied` with the access-denied message |
| Administrator opens `/Admin` and `/Dashboard` | HTTP 200, admin dashboard content |
| User role header on `/Admin` | Redirect to `/Account/AccessDenied` |
| Standard user opens another profile | Redirect to `/Account/AccessDenied` |
| Standard user opens own profile | HTTP 200 |
| Administrator opens another profile | HTTP 200 |

These checks confirm server-side authorization. Hiding navigation links is not treated as access control.

## How to run

```powershell
dotnet test SafeVault.sln
```

## Actual results

Command:

```powershell
dotnet test SafeVault.sln --verbosity normal
```

Result recorded on 27 December 2026:

```text
Test Run Successful.
Total tests: 105
     Passed: 105
 Total time: 9.6303 Seconds
```

| Outcome | Count |
| --- | --- |
| Passed | 105 |
| Failed | 0 |
| Skipped | 0 |

The authentication and authorization fixtures contributed 29 passing tests in the filtered run (`TestAuthentication` and `TestAuthorization`). The full solution run included those tests plus the earlier validation, persistence, XSS, and page tests.

Observed authentication results:

- Valid registration redirected to `/Dashboard` and stored an Identity password hash rather than `Vault!User1234`.
- Empty fields, invalid email addresses, weak passwords, mismatched confirmation, and duplicate usernames were rejected without creating an extra account.
- Valid login issued the `SafeVault.Auth` cookie and opened `/Dashboard`.
- Invalid credentials returned `Invalid login attempt.`
- Logout cleared the session, and a later `/Dashboard` request redirected to `/Account/Login`.
- Registration ignored a caller-supplied `Admin` role and assigned only `User`.

Observed authorization results with mocked authentication:

- Unauthenticated requests to protected pages redirected to `/Account/Login`.
- A mocked `User` opened `/Dashboard` and was redirected from `/Admin` to `/Account/AccessDenied`.
- A mocked `Admin` opened `/Admin`.
- A mocked user could view only their own profile; another user's profile redirected to the access-denied page.

All 105 tests passed.
