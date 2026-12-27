# Initial security tests

This document describes the NUnit security tests added for the existing SafeVault implementation and records the results of the test run performed on 27 December 2026.

## Scope

The tests cover the current profile form, SQLite repository, and Razor rendering behavior:

- Input validation for username and email address
- SQL injection-style input passed through parameterized queries
- HTML and script-like input handling
- XSS protection through rendered HTML output

Database tests use an isolated temporary SQLite file created by `SqliteTestDatabase`. Web tests use `SafeVaultWebApplicationFactory`, which points the application at a separate temporary database. Neither suite uses the local development database under `App_Data`.

## Test classes

| File | Purpose |
| --- | --- |
| `SafeVault.Tests/TestInputValidation.cs` | Valid input, empty required fields, invalid email format, excessive length, disallowed username characters, and HTML/script-like input |
| `SafeVault.Tests/TestDatabaseSecurity.cs` | Parameterized query behavior, injection payloads, and confirmation that unrelated records remain unchanged |
| `SafeVault.Tests/TestXssProtection.cs` | Rendered-output checks that untrusted values are HTML-encoded |

Supporting functional tests remain in `ProfilePageTests.cs` and `UserProfileRepositoryTests.cs`.

## What the tests verify

### Input validation

`TestInputValidation` uses DataAnnotations against `UserProfileInput`.

- Valid usernames such as `vault_user` and `safe-vault` are accepted unchanged.
- Valid email addresses such as `user@example.com` are accepted unchanged.
- Empty, null, or whitespace-only username and email values are rejected.
- Invalid email formats are rejected with `Enter a valid email address.`
- Usernames longer than 32 characters and email addresses longer than 254 characters are rejected.
- Usernames containing spaces, `@`, `.`, `!`, quotes, or SQL punctuation are rejected.
- HTML and script-like usernames and email addresses are rejected without rewriting the submitted value.

### SQL injection

`TestDatabaseSecurity` sends untrusted values to `SqliteUserProfileRepository` and then inspects the isolated database directly.

Search payloads include:

- `' OR '1'='1`
- `' OR 1=1 --`
- `ada_vault' OR '1'='1`
- `'; DROP TABLE UserProfiles; --`
- `'; DELETE FROM UserProfiles; --`
- `' UNION SELECT UserId, Username, Email FROM UserProfiles --`

Each payload is treated as a literal username. The search returns no profile, the `UserProfiles` table remains present, and the fictional demonstration rows `ada_vault`, `alan_safe`, and `grace_secure` are unchanged.

Create tests store injection-style usernames and email addresses as literal values. After those inserts, the demonstration records are still present and the table has exactly one additional row.

### XSS and output encoding

`TestXssProtection` inspects rendered HTML rather than validation attributes alone.

- A rejected profile submission containing `<script>alert(1)</script>` redisplays the value as `&lt;script&gt;alert(1)&lt;/script&gt;`.
- Search not-found messages encode script-like and HTML usernames.
- A stored username containing `<script>xss</script>` is encoded on `/Profiles/Details/{id}`.
- A stored username containing `<b>stored</b>` is encoded on the search result page.

These checks confirm that Razor output encoding is applied when untrusted content is rendered. Input validation still rejects markup on the profile form; encoding is verified separately so protection does not depend on validation alone.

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
Total tests: 76
     Passed: 76
 Total time: 2.4949 Seconds
```

| Outcome | Count |
| --- | --- |
| Passed | 76 |
| Failed | 0 |
| Skipped | 0 |

All input-validation, SQL-injection, XSS rendered-output, and supporting functional tests passed. No test modified unrelated demonstration records, and no rendered response contained an executable script or HTML payload.
