using SafeVault.Web.Models;

namespace SafeVault.Web.Data;

public interface IUserProfileRepository
{
    Task<CreateUserProfileResult> CreateAsync(
        string username,
        string email,
        CancellationToken cancellationToken = default);

    Task<UserProfile?> GetByIdAsync(
        long userId,
        CancellationToken cancellationToken = default);

    Task<UserProfile?> FindByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default);
}
