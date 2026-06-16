using IntwoPulse.Domain.Entities;
using IntwoPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IntwoPulse.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(u => u.UserId);

        builder.Property(u => u.UserId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(u => u.EntraObjectId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(u => u.EntraTenantId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(u => u.Email)
            .HasMaxLength(320)
            .IsRequired();

        builder.Property(u => u.DisplayName)
            .HasMaxLength(200);

        builder.Property(u => u.Status)
            .HasColumnType("tinyint")
            .HasDefaultValue(UserStatus.Pending);

        builder.Property(u => u.IsIntwoAdmin)
            .HasDefaultValue(false);

        builder.Property(u => u.CreatedUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(u => u.CustomerId)
            .HasDatabaseName("IX_Users_Customer")
            .HasFilter("[CustomerId] IS NOT NULL");

        builder.HasIndex(u => new { u.EntraTenantId, u.EntraObjectId })
            .IsUnique()
            .HasDatabaseName("UQ_UserIdentity");

        builder.HasOne(u => u.Customer)
            .WithMany(c => c.Users)
            .HasForeignKey(u => u.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
