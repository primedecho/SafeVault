namespace SafeVault.Web.Data;

/// <summary>
/// Represents a persistence failure without exposing provider details to callers.
/// </summary>
public sealed class DataAccessException : Exception
{
    public DataAccessException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
