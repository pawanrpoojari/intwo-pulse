using IntwoPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IntwoPulse.Infrastructure.Persistence.Configurations;

public sealed class UserLegalEntityConfiguration : IEntityTypeConfiguration<UserLegalEntity>
{
    public void Configure(EntityTypeBuilder<UserLegalEntity> builder)
    {
        builder.ToTable("UserLegalEntities");

        builder.HasKey(le => le.UserLegalEntityId);

        builder.Property(le => le.UserLegalEntityId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(le => le.LegalEntity)
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(le => new { le.UserId, le.LegalEntity })
            .IsUnique()
            .HasDatabaseName("UQ_UserLE");

        builder.HasOne(le => le.User)
            .WithMany(u => u.LegalEntities)
            .HasForeignKey(le => le.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
