using Microsoft.Data.Sqlite;

namespace SafeVault.Web.Data;

public static class SqliteConnectionStringResolver
{
    public const string DefaultConnectionString = "Data Source=App_Data/safevault.db";

    public static string Resolve(string? configuredConnectionString, string contentRootPath)
    {
        var connectionString = string.IsNullOrWhiteSpace(configuredConnectionString)
            ? DefaultConnectionString
            : configuredConnectionString;

        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(builder.DataSource) ||
            builder.DataSource is ":memory:" ||
            Path.IsPathRooted(builder.DataSource))
        {
            return builder.ConnectionString;
        }

        builder.DataSource = Path.GetFullPath(Path.Combine(contentRootPath, builder.DataSource));
        return builder.ConnectionString;
    }

    public static void EnsureDatabaseDirectoryExists(string connectionString)
    {
        var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
        if (string.IsNullOrWhiteSpace(dataSource) || dataSource is ":memory:")
        {
            return;
        }

        var directory = Path.GetDirectoryName(dataSource);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
