using Azure.Identity;

namespace BuildingBlocks.Configuration;

/// <summary>
/// Adds Azure Key Vault as a configuration source when AZURE_KEY_VAULT_URI is set.
/// Locally the variable is absent, so developers use appsettings / .env placeholders.
/// In Azure, Managed Identity (DefaultAzureCredential) authenticates to Key Vault,
/// so no secret is ever stored in code or in the container image.
/// </summary>
public static class KeyVaultExtensions
{
    public static WebApplicationBuilder AddKeyVaultIfConfigured(this WebApplicationBuilder builder)
    {
        var vaultUri = builder.Configuration["AZURE_KEY_VAULT_URI"];
        if (!string.IsNullOrWhiteSpace(vaultUri))
        {
            builder.Configuration.AddAzureKeyVault(
                new Uri(vaultUri), new DefaultAzureCredential());
        }
        return builder;
    }
}
