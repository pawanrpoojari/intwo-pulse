using IntwoPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IntwoPulse.Infrastructure.Persistence.Configurations;

public sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("AuditEvents");

        builder.HasKey(a => a.AuditEventId);

        builder.Property(a => a.AuditEventId)
            .UseIdentityColumn();

        builder.Property(a => a.Action)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(a => a.TargetType)
            .HasMaxLength(80);

        builder.Property(a => a.TargetId)
            .HasMaxLength(120);

        builder.Property(a => a.Detail)
            .HasColumnType("nvarchar(max)");

        builder.Property(a => a.CreatedUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(a => new { a.CustomerId, a.CreatedUtc })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Audit_Customer");
    }
}
