namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ProposalServiceModelConfiguration : IEntityTypeConfiguration<ProposalServiceModel>
{
    public void Configure(EntityTypeBuilder<ProposalServiceModel> builder)
    {
        builder.ToTable("ProposalServices");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.ProposalId).IsRequired();
        builder.Property(x => x.ProposalItemId).IsRequired();
        builder.Property(x => x.ServiceId).IsRequired();
        builder.Property(x => x.ServiceVersion).IsRequired();
        builder.Property(x => x.Description).IsRequired().HasMaxLength(255);
        builder.Property(x => x.Type).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Classification).IsRequired(false).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.DeadlineDays).IsRequired();

        builder.Property(x => x.PriceAtTime).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.BasePriceAtTime).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.FinancialPriceAtTime).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.CommercialPriceAtTime).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.CommercialWeightAtTime).IsRequired().HasPrecision(5, 2);
        builder.Property(x => x.Quantity).IsRequired();
        builder.Property(x => x.LineTotal).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.RoleHoursJson).IsRequired().HasColumnType("longtext");

        builder.HasIndex(x => x.ProposalId);
        builder.HasIndex(x => x.ProposalItemId);
        builder.HasIndex(x => x.ServiceId);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
