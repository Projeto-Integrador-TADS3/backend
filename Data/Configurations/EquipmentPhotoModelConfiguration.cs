namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class EquipmentPhotoModelConfiguration : IEntityTypeConfiguration<EquipmentPhotoModel>
{
    public void Configure(EntityTypeBuilder<EquipmentPhotoModel> builder)
    {
        builder.ToTable("EquipmentPhotos");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.EquipmentId).IsRequired();

        builder.Property(x => x.S3Key)
            .IsRequired()
            .HasMaxLength(512);

        builder.Property(x => x.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.SizeBytes).IsRequired();

        builder.Property(x => x.IsPrimary)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.Order).IsRequired();

        builder.Property(x => x.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.DeletedAt).IsRequired(false);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);

        builder.HasIndex(x => x.S3Key).IsUnique();
        builder.HasIndex(x => new { x.EquipmentId, x.IsDeleted });

        builder.HasOne(x => x.Equipment)
            .WithMany(e => e.Photos)
            .HasForeignKey(x => x.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Soft-delete query filter — deleted photos never leak into reads.
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
