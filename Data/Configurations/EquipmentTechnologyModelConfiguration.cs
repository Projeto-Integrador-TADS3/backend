namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class EquipmentTechnologyModelConfiguration : IEntityTypeConfiguration<EquipmentTechnologyModel>
{
    public void Configure(EntityTypeBuilder<EquipmentTechnologyModel> builder)
    {
        builder.ToTable("EquipmentTechnologies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.EquipmentId).IsRequired();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Description).IsRequired().HasColumnType("longtext");
        builder.HasIndex(x => new { x.EquipmentId, x.Name }).IsUnique();
        builder.HasOne(x => x.Technology)
            .WithMany()
            .HasForeignKey(x => x.TechnologyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
