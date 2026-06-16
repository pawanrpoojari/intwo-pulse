using IntwoPulse.Application.Abstractions;
using IntwoPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IntwoPulse.Infrastructure.Dynamics;

public sealed class TenantResolver(AppDbContext db) : ITenantResolver
{
    public async Task<DynamicsTenantConfig> GetDynamicsConfigAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var config = await db.DynamicsConfigs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(c => c.Customer)
            .FirstOrDefaultAsync(c => c.CustomerId == customerId && c.IsActive, cancellationToken);

        if (config is null)
        {
            throw new InvalidOperationException(
                $"No active Dynamics configuration found for customer {customerId}.");
        }

        return new DynamicsTenantConfig(
            config.CustomerId,
            config.Customer.Name,
            config.EntraTenantId,
            config.EnvironmentUrl.TrimEnd('/'),
            config.DefaultLegalEntity);
    }
}
