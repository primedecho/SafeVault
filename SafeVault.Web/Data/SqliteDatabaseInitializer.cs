using Microsoft.Data.Sqlite;

namespace SafeVault.Web.Data;

/// <summary>
/// Applies the SafeVault schema and inserts fictional demonstration profiles.
/// </summary>
public sealed class SqliteDatabaseInitializer
{
    private static readonly (string Username, string Email)[] DemonstrationProfiles =
    [
        ("ada_vault", "ada.lovelace@example.com"),
        ("alan_safe", "alan.turing@example.org"),
        ("grace_secure", "grace.hopper@example.net")
    ];

    private readonly string _connectionString;
    private readonly string _schemaPath;
    private readonly ILogger<SqliteDatabaseInitializer> _logger;

    public SqliteDatabaseInitializer(
        string connectionString,
        string schemaPath,
        ILogger<SqliteDatabaseInitializer> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaPath);
        _connectionString = connectionString;
        _schemaPath = schemaPath;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        SqliteConnectionStringResolver.EnsureDatabaseDirectoryExists(_connectionString);

        if (!File.Exists(_schemaPath))
        {
            throw new FileNotFoundException("The SafeVault database schema file was not found.", _schemaPath);
        }

        var schemaSql = await File.ReadAllTextAsync(_schemaPath, cancellationToken);

        try
        {
            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using (var schemaCommand = connection.CreateCommand())
            {
                schemaCommand.CommandText = schemaSql;
                await schemaCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            foreach (var profile in DemonstrationProfiles)
            {
                await InsertDemonstrationProfileAsync(connection, profile.Username, profile.Email, cancellationToken);
            }
        }
        catch (SqliteException ex)
        {
            _logger.LogError(ex, "Failed to initialize the SafeVault SQLite database.");
            throw new DataAccessException("A database error occurred while initializing storage.", ex);
        }
    }

    private static async Task InsertDemonstrationProfileAsync(
        SqliteConnection connection,
        string username,
        string email,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT OR IGNORE INTO UserProfiles (Username, Email)
            VALUES ($username, $email);
            """;

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$username", username);
        command.Parameters.AddWithValue("$email", email);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
