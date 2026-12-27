# SafeVault documentation

This directory holds project documentation for SafeVault.

- [01-Input-Validation.md](01-Input-Validation.md) — profile form validation rules, server-side checks, anti-forgery protection, and output encoding
- [02-SQL-Injection-Prevention.md](02-SQL-Injection-Prevention.md) — SQL injection, parameterized queries, and SQLite data access
- [03-Initial-Security-Tests.md](03-Initial-Security-Tests.md) — NUnit validation, SQL injection, and XSS tests with recorded results
- [04-Authentication.md](04-Authentication.md) — registration, password hashing, login verification, lockout, and cookie sessions
- [05-Role-Based-Authorization.md](05-Role-Based-Authorization.md) — roles, authorization policies, dashboards, and profile ownership
- [06-Authentication-Tests.md](06-Authentication-Tests.md) — authentication and authorization integration tests with recorded results
- [07-Security-Audit.md](07-Security-Audit.md) — defensive security audit findings, remediations, and verification results
- [08-Final-Security-Testing.md](08-Final-Security-Testing.md) — security regression tests, dependency review, and recorded results
- [../REFLECTION.md](../REFLECTION.md) — reflective summary of findings, controls, debugging, tests, and AI assistance
- [../submission/Submission.md](../submission/Submission.md) — Coursera submission notes and grading-criteria mapping

The solution contains:

- `SafeVault.Web` — ASP.NET Core Razor Pages application
- `SafeVault.Tests` — NUnit test project that references the web application
