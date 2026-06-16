using IntwoPulse.Application.Abstractions;
using IntwoPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IntwoPulse.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant)
    : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<CustomerDynamicsConfig> DynamicsConfigs => Set<CustomerDynamicsConfig>();

    public DbSet<User> Users => Set<User>();

    public DbSet<UserLegalEntity> UserLegalEntities => Set<UserLegalEntity>();

    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Tenant isolation. Intwo admins bypass the filter (they manage all tenants).
        // CustomerId is NEVER taken from request input — only from ITenantContext set by the auth pipeline.
        modelBuilder.Entity<Customer>().HasQueryFilter(c =>
            tenant.IsIntwoAdmin || c.CustomerId == tenant.CustomerId);

        modelBuilder.Entity<User>().HasQueryFilter(u =>
            tenant.IsIntwoAdmin || u.CustomerId == tenant.CustomerId);

        modelBuilder.Entity<CustomerDynamicsConfig>().HasQueryFilter(c =>
            tenant.IsIntwoAdmin || c.CustomerId == tenant.CustomerId);

        modelBuilder.Entity<UserLegalEntity>().HasQueryFilter(le =>
            tenant.IsIntwoAdmin || le.User.CustomerId == tenant.CustomerId);

        modelBuilder.Entity<FeatureFlag>().HasQueryFilter(f =>
            tenant.IsIntwoAdmin || f.User.CustomerId == tenant.CustomerId);

        modelBuilder.Entity<AuditEvent>().HasQueryFilter(a =>
            tenant.IsIntwoAdmin || a.CustomerId == tenant.CustomerId);
    }
}
