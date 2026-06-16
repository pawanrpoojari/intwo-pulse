using IntwoPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IntwoPulse.Infrastructure.Persistence.Configurations;

public sealed class CustomerDynamicsConfigConfiguration : IEntityTypeConfiguration<CustomerDynamicsConfig>
{
    public void Configure(EntityTypeBuilder<CustomerDynamicsConfig> builder)
    {
        builder.ToTable("CustomerDynamicsConfigs");

        builder.HasKey(c => c.ConfigId);

        builder.Property(c => c.ConfigId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(c => c.EntraTenantId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(c => c.EnvironmentUrl)
            .HasMaxLength(400)
            .IsRequired();

        builder.Property(c => c.DefaultLegalEntity)
            .HasMaxLength(20);

        builder.Property(c => c.AdminConsentGranted)
            .HasDefaultValue(false);

        builder.Property(c => c.IsActive)
            .HasDefaultValue(true);

        builder.Property(c => c.CreatedUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(c => c.CustomerId)
            .HasDatabaseName("IX_Config_Customer");

        builder.HasIndex(c => new { c.CustomerId, c.EnvironmentUrl })
            .IsUnique()
            .HasDatabaseName("UQ_CustomerEnv");

        builder.HasOne(c => c.Customer)
            .WithMany(c => c.DynamicsConfigs)
            .HasForeignKey(c => c.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
