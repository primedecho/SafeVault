namespace SafeVault.Web.Models;

/// <summary>
/// Persisted SafeVault user profile.
/// </summary>
public sealed class UserProfile
{
    public long UserId { get; init; }

    public required string Username { get; init; }

    public required string Email { get; init; }
}
