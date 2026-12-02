namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ServiceModelConfiguration : IEntityTypeConfiguration<ServiceModel>
{
    public void Configure(EntityTypeBuilder<ServiceModel> builder)
    {
        builder.ToTable("Services");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.EquipmentId)
            .IsRequired();

        builder.HasOne(x => x.Technology)
            .WithMany()
            .HasForeignKey(x => x.TechnologyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.EngineerHours).IsRequired().HasPrecision(10, 2).HasDefaultValue(0m);
        builder.Property(x => x.TechnicianHours).IsRequired().HasPrecision(10, 2).HasDefaultValue(0m);

        builder.Property(x => x.Price)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(x => x.BasePrice).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.FinancialPrice).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.CommercialPrice).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.CommercialWeight).IsRequired().HasPrecision(5, 2);

        builder.Property(x => x.DeadlineDays)
            .IsRequired();

        builder.Property(x => x.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Version).IsRequired().HasDefaultValue(1);

        builder.HasIndex(x => x.EquipmentId);

        builder.HasMany(x => x.ProposalServices)
            .WithOne(x => x.Service)
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.RoleHours)
            .WithOne(x => x.Service)
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);
    }
}
