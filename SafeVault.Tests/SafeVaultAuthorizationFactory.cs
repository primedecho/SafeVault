using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace SafeVault.Tests;

/// <summary>
/// Hosts SafeVault with a temporary database and mocked authentication.
/// Real login, cookies, and password verification are not used by this factory.
/// </summary>
internal sealed class SafeVaultAuthorizationFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } = Path.Combine(
        Path.GetTempPath(),
        $"safevault-authz-web-{Guid.NewGuid():N}.db");

    public string IdentityDatabasePath { get; } = Path.Combine(
        Path.GetTempPath(),
        $"safevault-authz-identity-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:SafeVault", $"Data Source={DatabasePath}");
        builder.UseSetting("ConnectionStrings:Identity", $"Data Source={IdentityDatabasePath}");
        builder.UseSetting("AdminProvisioning:Enabled", "false");
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultForbidScheme = TestAuthHandler.SchemeName;
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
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
