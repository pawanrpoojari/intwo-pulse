using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IntwoPulse.Infrastructure.Security;

public sealed class KeyVaultHealthCheck(SecretClient secretClient) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await secretClient.GetPropertiesOfSecretsAsync(cancellationToken)
                .AsPages(pageSizeHint: 1)
                .GetAsyncEnumerator(cancellationToken)
                .MoveNextAsync();

            return HealthCheckResult.Healthy("Key Vault is reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Key Vault is not reachable.", ex);
        }
    }
}
