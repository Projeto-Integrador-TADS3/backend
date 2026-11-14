namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class CriticalAnalysisModelConfiguration : IEntityTypeConfiguration<CriticalAnalysisModel>
{
    public void Configure(EntityTypeBuilder<CriticalAnalysisModel> builder)
    {
        builder.ToTable("CriticalAnalyses");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.Content)
            .IsRequired()
            .HasColumnType("longtext");

        builder.Property(x => x.EngineerHours).IsRequired().HasPrecision(10, 2).HasDefaultValue(0m);
        builder.Property(x => x.TechnicianHours).IsRequired().HasPrecision(10, 2).HasDefaultValue(0m);
        builder.Property(x => x.Version).IsRequired().HasDefaultValue(1);

        builder.HasMany(x => x.Equipments)
            .WithOne(x => x.CriticalAnalysis)
            .HasForeignKey(x => x.CriticalAnalysisId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);
    }
}
