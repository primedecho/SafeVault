using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SafeVault.Web.Security;

namespace SafeVault.Web.Data;

/// <summary>
/// Creates application roles and provisions a local development administrator
/// from configuration. Registration never accepts a caller-supplied role.
/// </summary>
public sealed class IdentityRoleInitializer
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly AdminProvisioningOptions _options;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<IdentityRoleInitializer> _logger;

    public IdentityRoleInitializer(
        RoleManager<IdentityRole> roleManager,
        UserManager<IdentityUser> userManager,
        IOptions<AdminProvisioningOptions> options,
        IHostEnvironment environment,
        ILogger<IdentityRoleInitializer> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _options = options.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        await EnsureRoleAsync(AppRoles.Admin);
        await EnsureRoleAsync(AppRoles.User);
        await AssignMissingUserRolesAsync();
        await ProvisionAdministratorAsync();
    }

    private async Task EnsureRoleAsync(string roleName)
    {
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            var result = await _roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Unable to create the {roleName} role.");
            }
        }
    }

    private async Task AssignMissingUserRolesAsync()
    {
        foreach (var user in _userManager.Users.ToList())
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Count == 0)
            {
                await _userManager.AddToRoleAsync(user, AppRoles.User);
            }
        }
    }

    private async Task ProvisionAdministratorAsync()
    {
        if (!_options.Enabled)
        {
            return;
        }

        if (!_environment.IsDevelopment())
        {
            _logger.LogWarning("Administrator provisioning is enabled outside Development and was skipped.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.Username) ||
            string.IsNullOrWhiteSpace(_options.Email) ||
            string.IsNullOrWhiteSpace(_options.Password))
        {
            _logger.LogWarning("Administrator provisioning is enabled, but the local credentials are incomplete.");
            return;
        }

        var admin = await _userManager.FindByNameAsync(_options.Username);
        if (admin is not null && !await _userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            _logger.LogWarning(
                "Administrator provisioning skipped because the configured username already belongs to a non-admin account.");
            return;
        }

        if (admin is null)
        {
            admin = new IdentityUser
            {
                UserName = _options.Username,
                Email = _options.Email,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(admin, _options.Password);
            if (!createResult.Succeeded)
            {
                _logger.LogError("Unable to provision the local administrator account.");
                return;
            }
        }

        if (!await _userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            await _userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }

        if (await _userManager.IsInRoleAsync(admin, AppRoles.User))
        {
            await _userManager.RemoveFromRoleAsync(admin, AppRoles.User);
        }
    }
}
