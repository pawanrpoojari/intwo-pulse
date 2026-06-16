using IntwoPulse.Application.Abstractions;
using IntwoPulse.Infrastructure.Dynamics;
using IntwoPulse.Infrastructure.Persistence;
using IntwoPulse.Infrastructure.Security;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IntwoPulse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<ID365Client, StubD365Client>();
        services.AddSingleton<OnboardedTenantRegistry>();
        services.AddSingleton<IOnboardedTenantRegistry>(sp => sp.GetRequiredService<OnboardedTenantRegistry>());
        services.AddHostedService(sp => sp.GetRequiredService<OnboardedTenantRegistry>());

        var connectionString = configuration.GetConnectionString("Sql");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:Sql' is not configured.");
        }

        services.AddDbContext<AppDbContext>((_, options) =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        var keyVaultUri = configuration["KeyVault:Uri"];
        if (!string.IsNullOrWhiteSpace(keyVaultUri))
        {
            services.AddSingleton(_ => new SecretClient(new Uri(keyVaultUri), new DefaultAzureCredential()));
            services.AddSingleton<KeyVaultHealthCheck>();
        }

        return services;
    }

    public static IHealthChecksBuilder AddInfrastructureHealthChecks(
        this IHealthChecksBuilder builder,
        IConfiguration configuration)
    {
        builder.AddDbContextCheck<AppDbContext>("database");

        if (!string.IsNullOrWhiteSpace(configuration["KeyVault:Uri"]))
        {
            builder.AddCheck<KeyVaultHealthCheck>("keyvault");
        }

        return builder;
    }
}
