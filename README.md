# SafeVault

SafeVault is an ASP.NET Core Razor Pages demonstration application for the Coursera course **Security and Authentication**. It stores only fictional profile data and shows how a small web application can enforce input validation, parameterized database access, output encoding, authentication, and role-based authorization.

The application does not store financial records, payment details, or a password vault.

Public repository: [https://github.com/primedecho/SafeVault](https://github.com/primedecho/SafeVault)

## Project overview

SafeVault lets a visitor register, sign in, and open a user dashboard. Administrators can open a separate admin dashboard. Authenticated users can create or search fictional profiles under server-side ownership rules.

Completed work includes:

- Validated profile, registration, login, and search forms
- SQLite profile persistence with parameterized queries
- ASP.NET Core Identity registration, login, logout, password hashing, and lockout
- `User` and `Admin` roles with protected dashboards and profile ownership checks
- NUnit security tests for validation, SQL injection, XSS, authentication, and authorization
- A defensive security audit and regression suite
- A consistent, accessible interface with validation and access-denied feedback

## Technologies used

| Area | Technology |
| --- | --- |
| Runtime | .NET 10 (`global.json` pins SDK 10.0.405) |
| Web framework | ASP.NET Core Razor Pages |
| Authentication | ASP.NET Core Identity with Entity Framework Core SQLite |
| Profile storage | SQLite through `Microsoft.Data.Sqlite` |
| Validation | DataAnnotations, a custom email attribute, and jQuery Unobtrusive Validation |
| Tests | NUnit, `Microsoft.AspNetCore.Mvc.Testing` |
| UI libraries | Bootstrap 5.3.3, jQuery 3.7.1 |

Direct application packages are on the .NET 10.0.16 line.

## Application architecture

```text
Browser
  └── Razor Pages (SafeVault.Web)
        ├── Account pages: register, login, logout, access denied
        ├── Dashboard and Admin pages
        ├── Profile create, search, and details pages
        ├── ASP.NET Core Identity (accounts, hashes, roles, cookies)
        └── SqliteUserProfileRepository (parameterized profile queries)

SQLite files created locally at runtime:
  SafeVault.Web/App_Data/safevault.db            profile records
  SafeVault.Web/App_Data/safevault-identity.db   Identity accounts and roles
```

Request flow:

1. Static files, HTTPS redirection, and browser security headers run first.
2. Authentication reads the `SafeVault.Auth` cookie.
3. Authorization applies `[Authorize]` or the `RequireAdmin` policy.
4. Page models validate input on the server, then call Identity or the profile repository.
5. Razor encodes rendered values.

Solution layout:

```text
SafeVault/
├── SafeVault.sln
├── SafeVault.Web/          ASP.NET Core Razor Pages application
├── SafeVault.Tests/        NUnit test project
├── database.sql            SQLite profile schema
├── docs/                   Stage documentation
├── submission/             Coursera submission notes
├── REFLECTION.md           Reflective summary
├── global.json
├── .gitignore
└── README.md
```

## Database setup instructions

No separate database server is required. On first start, SafeVault:

1. Creates `SafeVault.Web/App_Data` if needed.
2. Applies `database.sql` to create `UserProfiles`.
3. Inserts the fictional demonstration profiles `ada_vault`, `alan_safe`, and `grace_secure` with parameterized statements.
4. Creates the Identity database and the `Admin` and `User` roles.

Connection strings in `SafeVault.Web/appsettings.json` point at those local files. `.gitignore` excludes `*.db`, `App_Data/`, and related SQLite sidecar files. Do not commit local databases.

To reset local data, stop the application and delete the files under `SafeVault.Web/App_Data`. The next start recreates the schema and demonstration profiles.

## Authentication and authorization implementation

Authentication uses ASP.NET Core Identity:

- Registration collects username, email, password, and confirmation.
- Identity stores a password hash. SafeVault does not store or display plaintext passwords.
- Passwords must be at least 12 characters and include uppercase, lowercase, a digit, a non-alphanumeric character, and at least four unique characters.
- Login uses `PasswordSignInAsync`. Unknown users, wrong passwords, and locked accounts all return `Invalid login attempt.`
- Five failed attempts lock the account for 15 minutes.
- A successful login issues the `SafeVault.Auth` cookie: `HttpOnly`, `SameSite=Lax`, 30-minute sliding expiration. The cookie is marked `Secure` outside Development.
- Logout is a POST that clears the cookie.
- Successful login follows `ReturnUrl` only when `Url.IsLocalUrl` accepts it.

Authorization is enforced on the server:

- `/Dashboard`, `/Profile`, `/Profiles/Search`, and `/Profiles/Details/{id}` require an authenticated account.
- `/Admin` requires the `RequireAdmin` policy.
- Unauthenticated requests to protected pages redirect to `/Account/Login`.
- Authenticated users without permission are sent to `/Account/AccessDenied`.
- Navigation links are a convenience. Direct URL requests are still authorized.

## Role permissions

| Role | How it is assigned | Permissions |
| --- | --- | --- |
| `User` | Assigned automatically at registration | Open the user dashboard, create a profile for the signed-in username, search or view only the matching profile |
| `Admin` | Provisioned from local Development configuration | Open the user and admin dashboards, create profile records, and review any stored fictional profile |

Registration ignores any caller-supplied role and never grants `Admin`. Ordinary users cannot elevate themselves.

Profile ownership is implemented in `SafeVault.Web/Security/ProfileAccess.cs`. A standard user may view a profile only when the stored username matches the account name, ignoring case. Administrators may view any profile.

## Input validation

Server-side validation is the security boundary. Client-side checks provide immediate feedback and are not trusted.

| Form | Rules |
| --- | --- |
| Username | Required, 3–32 characters, letters, digits, underscores, and hyphens only |
| Email | Required, maximum 254 characters, complete address with a dotted domain; display-name forms, whitespace, and consecutive or edge dots are rejected |
| Password | Required, Identity complexity policy, confirmation must match |
| Search username | Required, maximum 32 characters; the value is still sent to SQLite as a parameter |

Invalid values are rejected. The application does not strip characters to force a value to become valid. Page handlers check `ModelState` before persistence or sign-in.

See [docs/01-Input-Validation.md](docs/01-Input-Validation.md).

## SQL injection prevention

`SqliteUserProfileRepository` binds every caller-supplied value:

- Create uses `$username` and `$email`
- Retrieve uses `$userId`
- Search uses `$username`

Demonstration inserts use the same parameter pattern. `database.sql` contains schema only. Input validation reduces malformed input and does not replace parameterized queries.

See [docs/02-SQL-Injection-Prevention.md](docs/02-SQL-Injection-Prevention.md).

## XSS prevention

Razor encodes `@` output by default. Application views do not use `Html.Raw` for user-provided data. Rejected form values, search messages, and stored profile fields are rendered as encoded text.

Validation also rejects markup in usernames and email addresses. Encoding remains in place so protection does not depend on validation alone. Responses include a same-origin Content-Security-Policy, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, and `Referrer-Policy: no-referrer`.

## Local demonstration accounts

SafeVault does not ship committed passwords.

1. Start the application in Development.
2. Register a normal account at `/Account/Register`. The account receives the `User` role.
3. Sign in at `/Account/Login`.
4. Search for a demonstration profile username such as `ada_vault`. Those rows are fictional profile records, not login accounts.

To provision the local administrator:

```powershell
dotnet user-secrets init --project SafeVault.Web
dotnet user-secrets set "AdminProvisioning:Password" "<local-admin-password>" --project SafeVault.Web
```

Choose a password that meets the Identity policy. Development settings already enable provisioning for username `safevault_admin` and email `safevault.admin@example.com`. The password must come from user secrets or another local secret store. Restart the application after setting the secret, then sign in as `safevault_admin`.

Provisioning runs only in Development. It does not elevate an existing non-admin account that already uses the reserved username. Registration rejects that reserved username.

NUnit tests create their own fictional accounts in isolated temporary databases. Those test fixtures are not local development credentials.

## Running the application

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet restore SafeVault.sln
dotnet build SafeVault.sln
dotnet run --project SafeVault.Web
```

Default launch URLs:

- HTTP: [http://localhost:5034](http://localhost:5034)
- HTTPS: [https://localhost:7190](https://localhost:7190)

Useful pages:

| Page | Access |
| --- | --- |
| `/` | Public |
| `/Account/Register`, `/Account/Login` | Public |
| `/Dashboard` | Authenticated users |
| `/Admin` | Administrators |
| `/Profile`, `/Profiles/Search`, `/Profiles/Details/{id}` | Authenticated users, with ownership checks |
| `/Account/AccessDenied` | Authenticated users without permission |

## Executing automated tests

```powershell
dotnet test SafeVault.sln
dotnet test SafeVault.sln -c Release
```

The tests create and delete temporary SQLite files. They do not need the local `App_Data` databases or an administrator password.

Optional dependency review:

```powershell
dotnet list SafeVault.sln package --vulnerable --include-transitive
```

## Actual testing results

Recorded on 27 December 2026 after the interface stage:

```text
dotnet test SafeVault.sln --verbosity minimal
Passed!  - Failed: 0, Passed: 139, Skipped: 0, Total: 139
```

```text
dotnet build SafeVault.sln -c Release
Build succeeded. 0 Warning(s), 0 Error(s)

dotnet test SafeVault.sln -c Release --no-build --verbosity minimal
Passed!  - Failed: 0, Passed: 139, Skipped: 0, Total: 139
```

```text
dotnet list SafeVault.sln package --vulnerable --include-transitive
SafeVault.Web: no vulnerable packages
SafeVault.Tests: no vulnerable packages
```

Earlier stage results remain in the docs:

| Stage | Result |
| --- | --- |
| Initial validation, SQL injection, and XSS tests | 76 passed |
| Authentication and authorization tests added | 105 passed |
| Security audit remediations | 111 passed |
| Regression suite | 139 passed in Debug and Release |

Local browser checks also covered registration, login, logout, invalid-login messaging, profile search, user denial of `/Admin`, administrator access to `/Admin`, and desktop and mobile layouts.

Passing tests show that the documented controls behaved as expected in this environment. They do not certify SafeVault for production use.

## Known security limitations

- The suite exercises current SafeVault code paths. It cannot prove the absence of undiscovered defects.
- Authorization tests that mock authentication headers are a test aid. They do not replace the real login and cookie tests.
- Browser security headers and Razor encoding reduce common web risks. They are not a substitute for deployment hardening, TLS operations, or monitoring.
- Registration reports that a username or email is already taken. Login failures remain generic.
- A signed-in user who requests another profile by identifier receives access-denied feedback. That response still shows the request was rejected.
- Search is an exact username lookup. It is not a directory of every stored profile.
- SafeVault uses cookie authentication for this Razor Pages application. It does not issue JWTs.
- Email confirmation, password reset, and multi-factor authentication are not implemented.
- Development mode can show detailed errors and uses local administrator provisioning. Production hosting must not enable Development.
- Dependency scanning reflects advisory data available on 27 December 2026.
- This project is a local demonstration. It is not a production certification.

## Documentation

- [docs/01-Input-Validation.md](docs/01-Input-Validation.md)
- [docs/02-SQL-Injection-Prevention.md](docs/02-SQL-Injection-Prevention.md)
- [docs/03-Initial-Security-Tests.md](docs/03-Initial-Security-Tests.md)
- [docs/04-Authentication.md](docs/04-Authentication.md)
- [docs/05-Role-Based-Authorization.md](docs/05-Role-Based-Authorization.md)
- [docs/06-Authentication-Tests.md](docs/06-Authentication-Tests.md)
- [docs/07-Security-Audit.md](docs/07-Security-Audit.md)
- [docs/08-Final-Security-Testing.md](docs/08-Final-Security-Testing.md)
- [REFLECTION.md](REFLECTION.md)
- [submission/Submission.md](submission/Submission.md)

## Configuration and secrets

Do not commit local databases, user secrets, or environment-specific sensitive configuration. `.gitignore` excludes SQLite files, `.env` files, `secrets.json`, and environment-specific `appsettings` files that may contain credentials.
