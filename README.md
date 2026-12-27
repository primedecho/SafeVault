# SafeVault

SafeVault is an ASP.NET Core Razor Pages web application with an NUnit test project. The current stage provides validated profiles, SQLite persistence, Identity authentication, role-based authorization, a defensive security audit, and security regression tests.

## Solution structure

```text
SafeVault/
├── SafeVault.sln
├── SafeVault.Web/          ASP.NET Core Razor Pages application
├── SafeVault.Tests/        NUnit test project (references SafeVault.Web)
├── database.sql            SQLite user profile schema
├── docs/                   Project documentation
├── global.json             Pins the .NET 10 SDK
├── .gitignore
└── README.md
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (supported LTS release)

## Build

```powershell
dotnet restore SafeVault.sln
dotnet build SafeVault.sln
```

## Test

```powershell
dotnet test SafeVault.sln
```

## Run the web application

```powershell
dotnet run --project SafeVault.Web
```

## Configuration and secrets

Do not commit local databases, user secrets, or environment-specific sensitive configuration. The `.gitignore` file excludes SQLite/SQL Server database files, `.env` files, `secrets.json`, and environment-specific `appsettings` files that may contain credentials.

Use [Secret Manager](https://learn.microsoft.com/aspnet/core/security/app-secrets) or environment variables for local secrets:

```powershell
dotnet user-secrets init --project SafeVault.Web
dotnet user-secrets set "AdminProvisioning:Password" "<local-admin-password>" --project SafeVault.Web
```

Administrator provisioning runs only in Development and reads the password from local configuration or user secrets. Do not commit that password.

## Documentation

See the [docs](docs/) directory for additional project documentation, including [input validation](docs/01-Input-Validation.md), [SQL injection prevention](docs/02-SQL-Injection-Prevention.md), [initial security tests](docs/03-Initial-Security-Tests.md), [authentication](docs/04-Authentication.md), [role-based authorization](docs/05-Role-Based-Authorization.md), [authentication tests](docs/06-Authentication-Tests.md), the [security audit](docs/07-Security-Audit.md), and [final security testing](docs/08-Final-Security-Testing.md).
