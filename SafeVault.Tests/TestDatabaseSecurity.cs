using Microsoft.Data.Sqlite;

namespace SafeVault.Tests;

/// <summary>
/// Database security tests that send SQL injection-style input through
/// parameterized repository queries against an isolated temporary SQLite file.
/// </summary>
public class TestDatabaseSecurity
{
    private SqliteTestDatabase _database = null!;

    [SetUp]
    public async Task SetUp()
    {
        _database = await SqliteTestDatabase.CreateAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _database.DisposeAsync();
    }

    [TestCase("' OR '1'='1")]
    [TestCase("' OR 1=1 --")]
    [TestCase("ada_vault' OR '1'='1")]
    [TestCase("'; DROP TABLE UserProfiles; --")]
    [TestCase("'; DELETE FROM UserProfiles; --")]
    [TestCase("' UNION SELECT UserId, Username, Email FROM UserProfiles --")]
    public async Task FindByUsernameAsync_InjectionPayload_DoesNotReturnUnrelatedRows(string payload)
    {
        var match = await _database.Repository.FindByUsernameAsync(payload);
        var remaining = await ReadStoredUsernamesAsync();

        Assert.That(match, Is.Null);
        Assert.That(remaining, Is.EquivalentTo(DemonstrationUsernames));
        Assert.That(await TableExistsAsync("UserProfiles"), Is.True);
    }

    [Test]
    public async Task FindByUsernameAsync_LiteralMatch_StillReturnsOnlyTheRequestedProfile()
    {
        var match = await _database.Repository.FindByUsernameAsync("ada_vault");
        var remaining = await ReadStoredUsernamesAsync();

        Assert.That(match, Is.Not.Null);
        Assert.That(match!.Username, Is.EqualTo("ada_vault"));
        Assert.That(match.Email, Is.EqualTo("ada.lovelace@example.com"));
        Assert.That(remaining, Is.EquivalentTo(DemonstrationUsernames));
    }

    [TestCase("x');DROP TABLE UserProfiles;--")]
    [TestCase("a');DELETE FROM UserProfiles;--")]
    public async Task CreateAsync_InjectionStyleUsername_IsStoredLiterallyAndLeavesOtherRowsUnchanged(string username)
    {
        Assert.That(username.Length, Is.LessThanOrEqualTo(32));

        var created = await _database.Repository.CreateAsync(username, "syntax.user@example.com");
        var retrieved = await _database.Repository.FindByUsernameAsync(username);
        var remaining = await ReadStoredUsernamesAsync();

        Assert.That(created.Succeeded, Is.True);
        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.Username, Is.EqualTo(username));
        Assert.That(remaining, Does.Contain("ada_vault"));
        Assert.That(remaining, Does.Contain("alan_safe"));
        Assert.That(remaining, Does.Contain("grace_secure"));
        Assert.That(remaining, Does.Contain(username));
        Assert.That(await TableExistsAsync("UserProfiles"), Is.True);
        Assert.That(remaining.Count, Is.EqualTo(DemonstrationUsernames.Length + 1));
    }

    [Test]
    public async Task CreateAsync_InjectionStyleEmail_IsStoredLiterallyAndLeavesOtherRowsUnchanged()
    {
        const string email = "user@example.com'; DELETE FROM UserProfiles; --";

        var created = await _database.Repository.CreateAsync("syntax_mail", email);
        var retrieved = await _database.Repository.FindByUsernameAsync("syntax_mail");
        var remaining = await ReadStoredUsernamesAsync();

        Assert.That(created.Succeeded, Is.True);
        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.Email, Is.EqualTo(email));
        Assert.That(remaining, Does.Contain("ada_vault"));
        Assert.That(remaining, Does.Contain("alan_safe"));
        Assert.That(remaining, Does.Contain("grace_secure"));
        Assert.That(await CountProfilesAsync(), Is.EqualTo(DemonstrationUsernames.Length + 1));
    }

    [Test]
    public async Task GetByIdAsync_DoesNotReturnAProfileForAnUnusedIdentifier()
    {
        var retrieved = await _database.Repository.GetByIdAsync(999_999);
        var remaining = await ReadStoredUsernamesAsync();

        Assert.That(retrieved, Is.Null);
        Assert.That(remaining, Is.EquivalentTo(DemonstrationUsernames));
    }

    private static readonly string[] DemonstrationUsernames = ["ada_vault", "alan_safe", "grace_secure"];

    private async Task<int> CountProfilesAsync()
    {
        await using var connection = new SqliteConnection(_database.ConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM UserProfiles;";
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private async Task<List<string>> ReadStoredUsernamesAsync()
    {
        await using var connection = new SqliteConnection(_database.ConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Username FROM UserProfiles ORDER BY Username;";

        var usernames = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            usernames.Add(reader.GetString(0));
        }

        return usernames;
    }

    private async Task<bool> TableExistsAsync(string tableName)
    {
        await using var connection = new SqliteConnection(_database.ConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM sqlite_master
            WHERE type = 'table' AND name = $tableName;
            """;
        command.Parameters.AddWithValue("$tableName", tableName);

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) == 1;
    }
}
