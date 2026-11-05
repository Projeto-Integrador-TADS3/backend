namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ProposalEventModelConfiguration : IEntityTypeConfiguration<ProposalEventModel>
{
    public void Configure(EntityTypeBuilder<ProposalEventModel> builder)
    {
        builder.ToTable("ProposalEvents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProposalId).IsRequired();
        builder.Property(x => x.Type).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.FromValue).IsRequired(false).HasMaxLength(60);
        builder.Property(x => x.ToValue).IsRequired(false).HasMaxLength(60);
        builder.Property(x => x.UserId).IsRequired(false);
        builder.Property(x => x.UserName).IsRequired().HasMaxLength(120);
        builder.HasIndex(x => x.ProposalId);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
