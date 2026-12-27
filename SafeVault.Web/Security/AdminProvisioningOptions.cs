namespace SafeVault.Web.Security;

public sealed class AdminProvisioningOptions
{
    public const string SectionName = "AdminProvisioning";

    public bool Enabled { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
