# SQL injection prevention

This document explains SQL injection, how parameterized queries prevent it, and how SafeVault keeps SQL instructions separate from user-supplied data.

## What SQL injection is

SQL injection happens when untrusted input is treated as part of a SQL command. If an application builds a statement by concatenating or interpolating user values, an attacker can change the meaning of the query.

A vulnerable search might look like this:

```csharp
var sql = "SELECT UserId, Username, Email FROM UserProfiles WHERE Username = '" + username + "'";
```

If `username` is `' OR '1'='1`, the database receives a condition that is always true. The query can return rows the caller should not see, or it can modify or delete data.

SafeVault does not build commands this way.

## Parameterized queries

A parameterized query sends the SQL text and the user values separately:

```csharp
command.CommandText = """
    SELECT UserId, Username, Email
    FROM UserProfiles
    WHERE Username = $username;
    """;
command.Parameters.AddWithValue("$username", username);
```

The database compiles the statement first. The value bound to `$username` is treated as data, even if it contains quotes, comment markers, or other SQL syntax. The submitted text cannot become extra SQL instructions.

SafeVault uses `Microsoft.Data.Sqlite` parameters for every query that includes user-supplied values:

| Operation | Parameter |
| --- | --- |
| Create a user profile | `$username`, `$email` |
| Retrieve a user profile | `$userId` |
| Search by username | `$username` |

The same pattern is used when inserting fictional demonstration profiles at startup.

## How the implementation separates SQL from user data

1. The schema lives in `database.sql`. It contains table definitions only. It does not include request data.
2. `SqliteUserProfileRepository` owns the SQL text for create, retrieve, and search operations.
3. Page models validate input, then pass the validated values to the repository.
4. The repository binds those values with `SqliteParameter` / `AddWithValue`.
5. Connections, commands, and readers are disposed with `await using`.
6. Duplicate usernames are rejected by a unique constraint and reported as a validation error.
7. Database exceptions and connection details are logged on the server. Users see a generic failure message.

Input validation from the previous stage still rejects malformed usernames and email addresses on the profile form. Validation reduces bad input, but it is not a substitute for parameterized queries. Search and repository methods still bind values even when the text looks like SQL.

## Demonstration data

The application inserts fictional profiles only:

| Username | Email address |
| --- | --- |
| `ada_vault` | `ada.lovelace@example.com` |
| `alan_safe` | `alan.turing@example.org` |
| `grace_secure` | `grace.hopper@example.net` |

Local SQLite database files are excluded from source control.

## How to verify

```powershell
dotnet test SafeVault.sln
dotnet run --project SafeVault.Web
```

Create a profile, search for a demonstration username such as `ada_vault`, and open the stored profile by user ID. Repository tests also submit SQL-like values and confirm they are stored or searched as literal data.
