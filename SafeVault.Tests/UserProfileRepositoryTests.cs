using SafeVault.Web.Data;

namespace SafeVault.Tests;

public class UserProfileRepositoryTests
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

    [Test]
    public async Task CreateAsync_StoresProfileAndAssignsUserId()
    {
        var result = await _database.Repository.CreateAsync("vault_user", "vault.user@example.com");

        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Profile, Is.Not.Null);
        Assert.That(result.Profile!.UserId, Is.GreaterThan(0));
        Assert.That(result.Profile.Username, Is.EqualTo("vault_user"));
        Assert.That(result.Profile.Email, Is.EqualTo("vault.user@example.com"));
    }

    [Test]
    public async Task GetByIdAsync_ReturnsStoredProfile()
    {
        var created = await _database.Repository.CreateAsync("vault_user", "vault.user@example.com");

        var retrieved = await _database.Repository.GetByIdAsync(created.Profile!.UserId);

        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.Username, Is.EqualTo("vault_user"));
        Assert.That(retrieved.Email, Is.EqualTo("vault.user@example.com"));
    }

    [Test]
    public async Task GetByIdAsync_ReturnsNullWhenProfileDoesNotExist()
    {
        var retrieved = await _database.Repository.GetByIdAsync(999_999);

        Assert.That(retrieved, Is.Null);
    }

    [Test]
    public async Task FindByUsernameAsync_ReturnsMatchingDemonstrationProfile()
    {
        var retrieved = await _database.Repository.FindByUsernameAsync("ada_vault");

        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.Username, Is.EqualTo("ada_vault"));
        Assert.That(retrieved.Email, Is.EqualTo("ada.lovelace@example.com"));
    }

    [Test]
    public async Task FindByUsernameAsync_IsCaseInsensitive()
    {
        var retrieved = await _database.Repository.FindByUsernameAsync("ADA_VAULT");

        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.Username, Is.EqualTo("ada_vault"));
    }

    [Test]
    public async Task CreateAsync_RejectsDuplicateUsername()
    {
        var first = await _database.Repository.CreateAsync("vault_user", "vault.user@example.com");
        var duplicate = await _database.Repository.CreateAsync("vault_user", "other.user@example.com");

        Assert.That(first.Succeeded, Is.True);
        Assert.That(duplicate.Succeeded, Is.False);
        Assert.That(duplicate.DuplicateUsername, Is.True);
        Assert.That(duplicate.Profile, Is.Null);
    }

    [Test]
    public async Task FindByUsernameAsync_TreatsInjectionPayloadAsLiteralUsername()
    {
        const string payload = "' OR '1'='1";

        var retrieved = await _database.Repository.FindByUsernameAsync(payload);

        Assert.That(retrieved, Is.Null);

        var demonstration = await _database.Repository.FindByUsernameAsync("ada_vault");
        Assert.That(demonstration, Is.Not.Null);
    }

    [Test]
    public async Task CreateAsync_StoresUsernameContainingSqlSyntaxAsLiteralValue()
    {
        const string username = "user');DROP";

        var created = await _database.Repository.CreateAsync(username, "syntax.user@example.com");
        var retrieved = await _database.Repository.FindByUsernameAsync(username);
        var demonstration = await _database.Repository.FindByUsernameAsync("grace_secure");

        Assert.That(created.Succeeded, Is.True);
        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved!.Username, Is.EqualTo(username));
        Assert.That(demonstration, Is.Not.Null);
    }
}
