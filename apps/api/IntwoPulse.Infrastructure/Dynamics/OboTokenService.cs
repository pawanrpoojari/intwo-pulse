using IntwoPulse.Application.Abstractions;
using IntwoPulse.Application.Exceptions;
using IntwoPulse.Infrastructure.Security;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Client;

namespace IntwoPulse.Infrastructure.Dynamics;

public sealed partial class OboTokenService(
    ConfidentialClientApplicationFactory factory,
    ITenantResolver tenants,
    IMemoryCache cache,
    ILogger<OboTokenService> logger) : IOboTokenService
{
    private static readonly TimeSpan RefreshBeforeExpiry = TimeSpan.FromMinutes(5);

    public async Task<string> AcquireForD365Async(
        string userAssertion,
        Guid customerId,
        string userOid,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"obo:{customerId}:{userOid}";
        if (cache.TryGetValue(cacheKey, out string? cachedToken) && !string.IsNullOrEmpty(cachedToken))
        {
            return cachedToken;
        }

        await factory.EnsureCertificateLoadedAsync(cancellationToken);

        DynamicsTenantConfig config;
        try
        {
            config = await tenants.GetDynamicsConfigAsync(customerId, cancellationToken);
        }
        catch (Exception ex)
        {
            LogDynamicsConfigFailed(customerId, ex);
            throw;
        }

        var authority = $"https://login.microsoftonline.com/{config.EntraTenantId}";
        var cca = factory.Create(authority);
        var scope = new[] { $"{config.EnvironmentUrl}/.default" };

        try
        {
            var result = await cca.AcquireTokenOnBehalfOf(scope, new UserAssertion(userAssertion))
                .ExecuteAsync(cancellationToken);

            var cacheDuration = result.ExpiresOn.UtcDateTime - DateTime.UtcNow - RefreshBeforeExpiry;
            if (cacheDuration > TimeSpan.Zero)
            {
                cache.Set(cacheKey, result.AccessToken, cacheDuration);
            }

            return result.AccessToken;
        }
        catch (MsalServiceException ex) when (IsAdminConsentRequired(ex))
        {
            LogAdminConsentRequired(config.CustomerName, config.CustomerId);
            throw new AdminConsentRequiredException(config.CustomerId, config.CustomerName);
        }
    }

    private static bool IsAdminConsentRequired(MsalServiceException ex) =>
        ex.ErrorCode == "invalid_grant" &&
        (ex.Message.Contains("AADSTS65001", StringComparison.OrdinalIgnoreCase) ||
         ex.Message.Contains("consent", StringComparison.OrdinalIgnoreCase));

    [LoggerMessage(
        Level = Microsoft.Extensions.Logging.LogLevel.Error,
        Message = "Failed to resolve Dynamics config for customer {CustomerId}")]
    private partial void LogDynamicsConfigFailed(Guid customerId, Exception exception);

    [LoggerMessage(
        Level = Microsoft.Extensions.Logging.LogLevel.Warning,
        Message = "Admin consent required for customer {CustomerName} ({CustomerId})")]
    private partial void LogAdminConsentRequired(string customerName, Guid customerId);
}
