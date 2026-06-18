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
using Microsoft.Extensions.Http.Resilience;

namespace IntwoPulse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddSingleton<OnboardedTenantRegistry>();
        services.AddSingleton<IOnboardedTenantRegistry>(sp => sp.GetRequiredService<OnboardedTenantRegistry>());
        services.AddHostedService(sp => sp.GetRequiredService<OnboardedTenantRegistry>());

        services.Configure<DynamicsOptions>(configuration.GetSection(DynamicsOptions.SectionName));
        services.AddMemoryCache();
        services.AddHttpContextAccessor();

        services.AddScoped<ITenantResolver, TenantResolver>();

        var demoMode = configuration.GetValue<bool>($"{DynamicsOptions.SectionName}:DemoMode");
        var keyVaultUri = configuration["KeyVault:Uri"];

        if (!demoMode && string.IsNullOrWhiteSpace(keyVaultUri))
        {
            throw new InvalidOperationException(
                "Dynamics:DemoMode is false but KeyVault:Uri is not configured. " +
                "Set KeyVault:Uri (for OBO certificate access) or set Dynamics:DemoMode to true for local demo data.");
        }

        if (!string.IsNullOrWhiteSpace(keyVaultUri))
        {
            services.AddSingleton(_ => new SecretClient(new Uri(keyVaultUri), new DefaultAzureCredential()));
            services.AddSingleton<KeyVaultHealthCheck>();
        }

        if (demoMode)
        {
            services.AddSingleton<DemoPurchaseRequisitionStore>();
            services.AddScoped<DemoD365Client>();
            services.AddScoped<ID365Client>(sp => sp.GetRequiredService<DemoD365Client>());
            services.AddScoped<ID365MetadataCache, DemoD365MetadataCache>();
        }
        else
        {
            services.AddScoped<IUserAssertionProvider, UserAssertionProvider>();
            services.AddSingleton<ICertificateProvider, KeyVaultCertificateProvider>();
            services.AddSingleton<ConfidentialClientApplicationFactory>();
            services.AddScoped<IOboTokenService, OboTokenService>();

            services.AddHttpClient<D365Client>()
                .AddStandardResilienceHandler(resilience =>
                {
                    resilience.Retry.ShouldRetryAfterHeader = true;
                    resilience.Retry.MaxRetryAttempts = 4;
                });

            services.AddHttpClient<D365MetadataCacheService>()
                .AddStandardResilienceHandler(resilience =>
                {
                    resilience.Retry.ShouldRetryAfterHeader = true;
                    resilience.Retry.MaxRetryAttempts = 4;
                });

            services.AddScoped<ID365Client>(sp => sp.GetRequiredService<D365Client>());
            services.AddScoped<ID365MetadataCache>(sp => sp.GetRequiredService<D365MetadataCacheService>());
        }

        var connectionString = configuration.GetConnectionString("Sql");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:Sql' is not configured.");
        }

        services.AddDbContext<AppDbContext>((_, options) =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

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
