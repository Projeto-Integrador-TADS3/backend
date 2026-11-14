namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ManufacturerModelConfiguration : IEntityTypeConfiguration<ManufacturerModel>
{
    public void Configure(EntityTypeBuilder<ManufacturerModel> builder)
    {
        builder.ToTable("Manufacturers");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.Version).IsRequired().HasDefaultValue(1);

        builder.HasMany(x => x.Equipments)
            .WithOne(x => x.Manufacturer)
            .HasForeignKey(x => x.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);
    }
}