namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class EquipmentModelConfiguration : IEntityTypeConfiguration<EquipmentModel>
{
    public void Configure(EntityTypeBuilder<EquipmentModel> builder)
    {
        builder.ToTable("Equipments");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.ManufacturerId)
            .IsRequired();

        builder.Property(x => x.Model)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.Version)
            .IsRequired()
            .HasDefaultValue(1);

        builder.HasMany(x => x.Technologies)
            .WithOne(x => x.Equipment)
            .HasForeignKey(x => x.EquipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(Models.Enums.EquipmentType.Ensaio);

        builder.Property(x => x.IsAccredited)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(x => x.ManufacturerModel)
            .WithMany()
            .HasForeignKey(x => x.ManufacturerModelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<EquipmentModel>()
            .WithMany()
            .HasForeignKey(x => x.SourceEquipmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasIndex(x => x.ManufacturerId);
        builder.HasIndex(x => x.ManufacturerModelId);

        builder.HasMany(x => x.Services)
            .WithOne(x => x.Equipment)
            .HasForeignKey(x => x.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);
    }
}
