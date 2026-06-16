using System.Security.Cryptography.X509Certificates;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Configuration;

namespace IntwoPulse.Infrastructure.Security;

public interface ICertificateProvider
{
    Task<X509Certificate2> GetOboCertificateAsync(CancellationToken cancellationToken);
}

public sealed class KeyVaultCertificateProvider(
    SecretClient? secretClient,
    IConfiguration configuration) : ICertificateProvider
{
    public async Task<X509Certificate2> GetOboCertificateAsync(CancellationToken cancellationToken)
    {
        if (secretClient is null)
        {
            throw new InvalidOperationException(
                "Key Vault is not configured. Set KeyVault:Uri or enable Dynamics:DemoMode for local development.");
        }

        var secretName = configuration["Dynamics:OboCertificateSecretName"] ?? "intwo-obo-cert";
        var secret = await secretClient.GetSecretAsync(secretName, cancellationToken: cancellationToken);
        var pfxBytes = Convert.FromBase64String(secret.Value.Value);
        return X509CertificateLoader.LoadPkcs12(pfxBytes, password: null, X509KeyStorageFlags.EphemeralKeySet);
    }
}
