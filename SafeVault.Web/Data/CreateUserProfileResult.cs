using SafeVault.Web.Models;

namespace SafeVault.Web.Data;

public sealed class CreateUserProfileResult
{
    public bool Succeeded { get; private init; }

    public bool DuplicateUsername { get; private init; }

    public UserProfile? Profile { get; private init; }

    public static CreateUserProfileResult Success(UserProfile profile) => new()
    {
        Succeeded = true,
        Profile = profile
    };

    public static CreateUserProfileResult Duplicate() => new()
    {
        DuplicateUsername = true
    };
}
