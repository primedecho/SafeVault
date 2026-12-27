using Microsoft.Data.Sqlite;
using SafeVault.Web.Models;

namespace SafeVault.Web.Data;

/// <summary>
/// SQLite data access for user profiles. Every statement that accepts user
/// values uses bound parameters rather than concatenated SQL.
/// </summary>
public sealed class SqliteUserProfileRepository : IUserProfileRepository
{
    private const int SqliteConstraintError = 19;

    private readonly string _connectionString;
    private readonly ILogger<SqliteUserProfileRepository> _logger;

    public SqliteUserProfileRepository(
        string connectionString,
        ILogger<SqliteUserProfileRepository> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
        _logger = logger;
    }

    public async Task<CreateUserProfileResult> CreateAsync(
        string username,
        string email,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        const string sql = """
            INSERT INTO UserProfiles (Username, Email)
            VALUES ($username, $email)
            RETURNING UserId, Username, Email;
            """;

        try
        {
            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.AddWithValue("$username", username);
            command.Parameters.AddWithValue("$email", email);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("The user profile insert did not return a stored row.");
            }

            return CreateUserProfileResult.Success(ReadProfile(reader));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == SqliteConstraintError)
        {
            _logger.LogInformation("Rejected a user profile because the username is already stored.");
            return CreateUserProfileResult.Duplicate();
        }
        catch (SqliteException ex)
        {
            _logger.LogError(ex, "Failed to create a user profile.");
            throw new DataAccessException("A database error occurred while creating the user profile.", ex);
        }
    }

    public async Task<UserProfile?> GetByIdAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT UserId, Username, Email
            FROM UserProfiles
            WHERE UserId = $userId;
            """;

        try
        {
            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.AddWithValue("$userId", userId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ReadProfile(reader);
        }
        catch (SqliteException ex)
        {
            _logger.LogError(ex, "Failed to retrieve a user profile by identifier.");
            throw new DataAccessException("A database error occurred while retrieving the user profile.", ex);
        }
    }

    public async Task<UserProfile?> FindByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(username);

        const string sql = """
            SELECT UserId, Username, Email
            FROM UserProfiles
            WHERE Username = $username;
            """;

        try
        {
            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.AddWithValue("$username", username);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ReadProfile(reader);
        }
        catch (SqliteException ex)
        {
            _logger.LogError(ex, "Failed to search for a user profile by username.");
            throw new DataAccessException("A database error occurred while searching for the user profile.", ex);
        }
    }

    private static UserProfile ReadProfile(SqliteDataReader reader) => new()
    {
        UserId = reader.GetInt64(0),
        Username = reader.GetString(1),
        Email = reader.GetString(2)
    };
}
