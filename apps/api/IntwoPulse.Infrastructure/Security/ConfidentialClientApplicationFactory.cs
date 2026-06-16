using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Configuration;
using Microsoft.Identity.Client;

namespace IntwoPulse.Infrastructure.Security;

public interface IConfidentialClientApplicationFactory
{
    IConfidentialClientApplication Create(string authority);
}

public sealed class ConfidentialClientApplicationFactory(
    ICertificateProvider certificateProvider,
    IConfiguration configuration) : IConfidentialClientApplicationFactory, IDisposable
{
    private readonly Lock _lock = new();
    private X509Certificate2? _certificate;
    private bool _disposed;

    public IConfidentialClientApplication Create(string authority)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var clientId = configuration["EntraClients:ApiClientId"]
            ?? configuration["AzureAd:ClientId"]
            ?? throw new InvalidOperationException("API client id is not configured.");

        var cert = _certificate ?? throw new InvalidOperationException(
            "OBO certificate has not been loaded. Ensure Key Vault is configured.");

        return ConfidentialClientApplicationBuilder
            .Create(clientId)
            .WithAuthority(authority)
            .WithCertificate(cert)
            .Build();
    }

    public async Task EnsureCertificateLoadedAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_certificate is not null)
        {
            return;
        }

        lock (_lock)
        {
            if (_certificate is not null)
            {
                return;
            }
        }

        var cert = await certificateProvider.GetOboCertificateAsync(cancellationToken);
        lock (_lock)
        {
            _certificate ??= cert;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _certificate?.Dispose();
        _disposed = true;
    }
}
