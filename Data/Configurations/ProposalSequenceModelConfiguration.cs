namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ProposalSequenceModelConfiguration : IEntityTypeConfiguration<ProposalSequenceModel>
{
    public void Configure(EntityTypeBuilder<ProposalSequenceModel> builder)
    {
        builder.ToTable("ProposalSequences");
        builder.HasKey(x => x.Year);
        builder.Property(x => x.Year).ValueGeneratedNever();
        builder.Property(x => x.LastSequence).IsRequired();
        builder.Property(x => x.Version).IsRequired().IsConcurrencyToken();
    }
}
