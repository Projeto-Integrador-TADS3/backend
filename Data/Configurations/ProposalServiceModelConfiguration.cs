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

        builder.Property(x => x.ProposalId)
            .IsRequired();

        builder.Property(x => x.ServiceId)
            .IsRequired();

        builder.Property(x => x.PriceAtTime)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.HasIndex(x => x.ProposalId);
        builder.HasIndex(x => x.ServiceId);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);
    }
}