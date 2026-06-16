using IntwoPulse.Application.Abstractions;
using IntwoPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IntwoPulse.Infrastructure.Security;

public sealed partial class OnboardedTenantRegistry(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<OnboardedTenantRegistry> logger) : IOnboardedTenantRegistry, IHostedService, IDisposable
{
    private readonly Lock _sync = new();
    private HashSet<string> _allowedTenants = new(StringComparer.OrdinalIgnoreCase);
    private Timer? _refreshTimer;

    public bool IsIssuerAllowed(string issuer)
    {
        if (!TryExtractTenantId(issuer, out var tenantId))
        {
            return false;
        }

        lock (_sync)
        {
            return _allowedTenants.Contains(tenantId);
        }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _ = RefreshAsync(cancellationToken);
        _refreshTimer = new Timer(
            _ => _ = RefreshAsync(CancellationToken.None),
            null,
            TimeSpan.FromMinutes(5),
            TimeSpan.FromMinutes(5));
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _refreshTimer?.Change(Timeout.Infinite, 0);
        return Task.CompletedTask;
    }

    public void Dispose() => _refreshTimer?.Dispose();

    internal async Task RefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var tenants = await db.DynamicsConfigs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(c => c.IsActive)
                .Select(c => c.EntraTenantId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var adminTenantId = configuration["IntwoAdmin:EntraTenantId"];
            if (!string.IsNullOrWhiteSpace(adminTenantId))
            {
                tenants.Add(adminTenantId);
            }

            int count;
            lock (_sync)
            {
                _allowedTenants = tenants.ToHashSet(StringComparer.OrdinalIgnoreCase);
                count = _allowedTenants.Count;
            }

            LogRefreshedAllowList(count);
        }
        catch (Exception ex)
        {
            LogRefreshFailed(ex);
        }
    }

    private static bool TryExtractTenantId(string issuer, out string tenantId)
    {
        tenantId = string.Empty;
        if (!Uri.TryCreate(issuer, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return false;
        }

        tenantId = segments[0];
        return !string.IsNullOrWhiteSpace(tenantId);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Refreshed onboarded tenant allow-list ({TenantCount} tenants).")]
    private partial void LogRefreshedAllowList(int tenantCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to refresh onboarded tenant allow-list.")]
    private partial void LogRefreshFailed(Exception exception);
}
