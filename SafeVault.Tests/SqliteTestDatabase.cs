using Microsoft.Extensions.Logging.Abstractions;
using SafeVault.Web.Data;

namespace SafeVault.Tests;

internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    public string DatabasePath { get; }

    public string ConnectionString { get; }

    public SqliteUserProfileRepository Repository { get; }

    private SqliteTestDatabase(string databasePath, string connectionString, SqliteUserProfileRepository repository)
    {
        DatabasePath = databasePath;
        ConnectionString = connectionString;
        Repository = repository;
    }

    public static async Task<SqliteTestDatabase> CreateAsync()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"safevault-repo-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={databasePath}";
        var schemaPath = FindSchemaPath();

        var initializer = new SqliteDatabaseInitializer(
            connectionString,
            schemaPath,
            NullLogger<SqliteDatabaseInitializer>.Instance);
        await initializer.InitializeAsync();

        var repository = new SqliteUserProfileRepository(
            connectionString,
            NullLogger<SqliteUserProfileRepository>.Instance);

        return new SqliteTestDatabase(databasePath, connectionString, repository);
    }

    public async ValueTask DisposeAsync()
    {
        TryDelete(DatabasePath);
        TryDelete(DatabasePath + "-shm");
        TryDelete(DatabasePath + "-wal");
        await Task.CompletedTask;
    }

    private static string FindSchemaPath()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "database.sql"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "database.sql")),
            Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "database.sql"))
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("Could not locate database.sql for repository tests.");
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Temporary test files may remain locked briefly on Windows.
        }
    }
}
