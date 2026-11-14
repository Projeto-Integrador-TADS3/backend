namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ProposalItemModelConfiguration : IEntityTypeConfiguration<ProposalItemModel>
{
    public void Configure(EntityTypeBuilder<ProposalItemModel> builder)
    {
        builder.ToTable("ProposalItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.ProposalId).IsRequired();
        builder.Property(x => x.Order).IsRequired();
        builder.Property(x => x.EquipmentId).IsRequired();
        builder.Property(x => x.EquipmentVersion).IsRequired();
        builder.Property(x => x.EquipmentName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.EquipmentModelName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ManufacturerId).IsRequired();
        builder.Property(x => x.ManufacturerName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Requirement).IsRequired().HasMaxLength(255);
        builder.Property(x => x.Scope).IsRequired().HasColumnType("longtext");
        // Ids de snapshot sem FK: o cadastro pode mudar/ser removido sem afetar a proposta.
        builder.Property(x => x.TechnologyId).IsRequired();
        builder.Property(x => x.TechnologyName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.TechnologyDescription).IsRequired().HasColumnType("longtext");
        builder.Property(x => x.CriticalAnalysisId).IsRequired();
        builder.Property(x => x.CriticalAnalysisVersion).IsRequired();
        builder.Property(x => x.CriticalAnalysisTitle).IsRequired().HasMaxLength(120);
        builder.Property(x => x.CriticalAnalysisContent).IsRequired().HasColumnType("longtext");
        builder.Property(x => x.EngineerHours).IsRequired().HasPrecision(10, 2);
        builder.Property(x => x.TechnicianHours).IsRequired().HasPrecision(10, 2);
        builder.Property(x => x.EquipmentQuantity).IsRequired();
        builder.Property(x => x.SampleQuantity).IsRequired();
        builder.Property(x => x.Subtotal).IsRequired().HasPrecision(18, 2);

        builder.HasIndex(x => x.ProposalId);
        builder.HasIndex(x => x.EquipmentId);

        builder.HasOne(x => x.Equipment)
            .WithMany()
            .HasForeignKey(x => x.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Services)
            .WithOne(x => x.ProposalItem)
            .HasForeignKey(x => x.ProposalItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
