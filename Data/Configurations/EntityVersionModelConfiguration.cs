namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class EntityVersionModelConfiguration : IEntityTypeConfiguration<EntityVersionModel>
{
    public void Configure(EntityTypeBuilder<EntityVersionModel> builder)
    {
        builder.ToTable("EntityVersions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(60);
        builder.Property(x => x.EntityId).IsRequired();
        builder.Property(x => x.Version).IsRequired();
        builder.Property(x => x.SnapshotJson).IsRequired().HasColumnType("longtext");
        builder.Property(x => x.ChangedByUserId).IsRequired(false);
        builder.Property(x => x.ChangedByUserName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ChangedAt).IsRequired();
        builder.HasIndex(x => new { x.EntityName, x.EntityId, x.Version }).IsUnique();
    }
}
