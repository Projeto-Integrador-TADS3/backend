namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class AuditLogModelConfiguration : IEntityTypeConfiguration<AuditLogModel>
{
    public void Configure(EntityTypeBuilder<AuditLogModel> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.EntityName)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.EntityId)
            .IsRequired();

        builder.Property(x => x.Action)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.PropertyName)
            .HasMaxLength(120);

        builder.Property(x => x.OldValue)
            .HasColumnType("longtext");

        builder.Property(x => x.NewValue)
            .HasColumnType("longtext");

        builder.Property(x => x.ChangedByUserId);

        builder.Property(x => x.ChangedByUserName)
            .IsRequired()
            .HasMaxLength(160);

        builder.Property(x => x.ChangedAt)
            .IsRequired();

        builder.HasIndex(x => new { x.EntityName, x.EntityId });
        builder.HasIndex(x => x.ChangedAt);
    }
}
