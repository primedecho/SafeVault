# SafeVault documentation

This directory holds project documentation for SafeVault.

- [01-Input-Validation.md](01-Input-Validation.md) — profile form validation rules, server-side checks, anti-forgery protection, and output encoding
- [02-SQL-Injection-Prevention.md](02-SQL-Injection-Prevention.md) — SQL injection, parameterized queries, and SQLite data access

The solution contains:

- `SafeVault.Web` — ASP.NET Core Razor Pages application
- `SafeVault.Tests` — NUnit test project that references the web application
