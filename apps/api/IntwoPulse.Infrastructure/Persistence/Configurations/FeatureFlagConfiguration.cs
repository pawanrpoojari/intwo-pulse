using IntwoPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IntwoPulse.Infrastructure.Persistence.Configurations;

public sealed class FeatureFlagConfiguration : IEntityTypeConfiguration<FeatureFlag>
{
    public void Configure(EntityTypeBuilder<FeatureFlag> builder)
    {
        builder.ToTable("FeatureFlags");

        builder.HasKey(f => f.FeatureFlagId);

        builder.Property(f => f.FeatureFlagId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(f => f.FeatureKey)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(f => f.IsEnabled)
            .HasDefaultValue(true);

        builder.HasIndex(f => new { f.UserId, f.FeatureKey })
            .IsUnique()
            .HasDatabaseName("UQ_UserFeature");

        builder.HasOne(f => f.User)
            .WithMany(u => u.FeatureFlags)
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
