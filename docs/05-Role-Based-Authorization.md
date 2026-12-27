# Role-based authorization

This document explains SafeVault roles, authorization policies, and how the application enforces access control on the server.

## Roles

SafeVault defines two ASP.NET Core Identity roles:

| Role | Purpose |
| --- | --- |
| `User` | Default role for newly registered accounts |
| `Admin` | Privileged role for the admin dashboard and unrestricted profile review |

Registration always assigns the `User` role. The registration form does not accept a role value, and ordinary users cannot grant themselves `Admin`.

## Administrator provisioning

The local administrator is created only when all of the following are true:

- The environment is Development
- `AdminProvisioning:Enabled` is true
- Username, email, and password are present in local configuration

Development settings may include the administrator username and email. The password must come from user secrets or another local secret store. It is not committed to source control.

```powershell
dotnet user-secrets set "AdminProvisioning:Password" "<local-admin-password>" --project SafeVault.Web
```

Provisioning outside Development is skipped.

## Pages and policies

| Page | Access |
| --- | --- |
| `/` | Public |
| `/Account/Register` | Public |
| `/Account/Login` | Public |
| `/Dashboard` | Authenticated users |
| `/Admin` | `Admin` role |
| `/Profile`, `/Profiles/Search`, `/Profiles/Details/{id}` | Authenticated users |

`[Authorize]` requires a signed-in account. The `RequireAdmin` policy requires authentication and the `Admin` role.

Unauthenticated requests to a restricted URL are redirected to `/Account/Login`. Authenticated users who lack the required role are redirected to `/Account/AccessDenied`, which explains that permission is missing.

## Navigation

The layout shows Dashboard for signed-in users and Admin only for administrators. Those links are a convenience. Direct requests to `/Dashboard` or `/Admin` are still authorized on the server.

## Profile ownership

`/Profiles/Details/{id}` loads the stored profile, then applies an ownership check:

- The signed-in user may view a profile whose username matches their account name
- Administrators may view any profile
- Any other authenticated user receives access-denied feedback

Search uses the same rule. A regular user who searches for another username does not receive that profile.

## How to verify

```powershell
dotnet test SafeVault.sln
dotnet run --project SafeVault.Web --launch-profile https
```

Register a user and confirm `/Dashboard` opens while `/Admin` is denied. Sign in as the provisioned administrator and confirm both dashboards open. Enter the restricted URLs directly rather than using navigation links.
