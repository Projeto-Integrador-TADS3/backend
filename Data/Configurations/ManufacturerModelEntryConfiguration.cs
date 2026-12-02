namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ManufacturerModelEntryConfiguration : IEntityTypeConfiguration<ManufacturerModelEntry>
{
    public void Configure(EntityTypeBuilder<ManufacturerModelEntry> builder)
    {
        builder.ToTable("ManufacturerModels");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ManufacturerId).IsRequired();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(ManufacturerModelEntry.NameMaxLength);
        builder.HasIndex(x => new { x.ManufacturerId, x.Name }).IsUnique();
        builder.HasOne(x => x.Manufacturer)
            .WithMany(x => x.ModelEntries)
            .HasForeignKey(x => x.ManufacturerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
