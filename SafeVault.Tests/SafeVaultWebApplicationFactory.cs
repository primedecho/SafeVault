using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SafeVault.Tests;

internal sealed class SafeVaultWebApplicationFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } = Path.Combine(
        Path.GetTempPath(),
        $"safevault-web-{Guid.NewGuid():N}.db");

    public string IdentityDatabasePath { get; } = Path.Combine(
        Path.GetTempPath(),
        $"safevault-identity-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:SafeVault", $"Data Source={DatabasePath}");
        builder.UseSetting("ConnectionStrings:Identity", $"Data Source={IdentityDatabasePath}");
        builder.UseSetting("AdminProvisioning:Enabled", "true");
        builder.UseSetting("AdminProvisioning:Username", AuthTestHelper.AdminUsername);
        builder.UseSetting("AdminProvisioning:Email", "safevault.admin@example.com");
        builder.UseSetting("AdminProvisioning:Password", AuthTestHelper.AdminPassword);
        builder.UseEnvironment("Development");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        TryDelete(DatabasePath);
        TryDelete(DatabasePath + "-shm");
        TryDelete(DatabasePath + "-wal");
        TryDelete(IdentityDatabasePath);
        TryDelete(IdentityDatabasePath + "-shm");
        TryDelete(IdentityDatabasePath + "-wal");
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
        }
    }
}
