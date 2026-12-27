# Authentication

This document explains how SafeVault registers accounts, verifies passwords, and maintains cookie-based sessions with ASP.NET Core Identity.

## Account store

Authentication accounts are stored by ASP.NET Core Identity with Entity Framework Core and SQLite.

- Identity database: `App_Data/safevault-identity.db`
- Profile lookup database: `App_Data/safevault.db`

Identity is the source of truth for usernames, email addresses, password hashes, and lockout state. The existing parameterized profile repository remains in place for profile create, retrieve, and search operations. Local database files are excluded from source control.

## Registration

The registration form at `/Account/Register` collects:

- Username
- Email address
- Password
- Password confirmation

Server-side validation reuses the established username and email rules. Passwords must be at least 12 characters and include uppercase, lowercase, a digit, and a non-alphanumeric character. Identity rejects passwords that do not meet this policy.

When registration succeeds, Identity stores a password hash. SafeVault does not store the plaintext password, does not implement custom cryptography, and does not display password hashes.

## Password hashing

Identity hashes passwords with its established password hasher, which uses PBKDF2 with a per-user salt. The stored value is a hash, not the original password. A later login does not decrypt that hash.

## Password verification and login

The login form at `/Account/Login` submits a username and password. `SignInManager.PasswordSignInAsync` asks Identity to hash the submitted password with the stored salt and compare it with the stored hash.

- A matching password creates an authenticated session.
- An unknown username, incorrect password, or locked account returns the same generic message: `Invalid login attempt.`

The application does not reveal whether the username exists, whether the password was wrong, or whether lockout is active.

## Lockout

Identity lockout is enabled for new users:

- Five failed login attempts lock the account.
- The lockout lasts 15 minutes.
- Failed attempts increment the Identity access-failed count.

This limits repeated password guessing without exposing lockout details to the caller.

## Authentication cookies

A successful login issues the `SafeVault.Auth` cookie.

| Setting | Behavior |
| --- | --- |
| HttpOnly | Script cannot read the cookie |
| Secure | Required outside Development; Development allows the local HTTP profile |
| SameSite | `Lax` |
| Expiration | 30 minutes, sliding |

HTTPS redirection is enabled. Non-development environments also enable HSTS. Authentication runs before authorization in the request pipeline.

## CSRF protection

Register, login, and logout are POST operations. Razor Pages form tag helpers emit an anti-forgery token, and requests without a valid token are rejected.

## Logout

Logout is a POST to `/Account/Logout`. Identity clears the authentication cookie and the session ends.

## Secrets and source control

Passwords, Identity database files, profile database files, and authentication secrets are not committed. Use Secret Manager or environment-specific configuration for deployment secrets.

## How to verify

```powershell
dotnet test SafeVault.sln
dotnet run --project SafeVault.Web --launch-profile https
```

Register an account, sign out, sign in with the correct password, and confirm that an incorrect password returns `Invalid login attempt.`
