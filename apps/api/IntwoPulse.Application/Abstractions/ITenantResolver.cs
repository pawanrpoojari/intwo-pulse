namespace IntwoPulse.Application.Abstractions;

public sealed record DynamicsTenantConfig(
    Guid CustomerId,
    string CustomerName,
    string EntraTenantId,
    string EnvironmentUrl,
    string? DefaultLegalEntity);

public interface ITenantResolver
{
    Task<DynamicsTenantConfig> GetDynamicsConfigAsync(Guid customerId, CancellationToken cancellationToken);
}
