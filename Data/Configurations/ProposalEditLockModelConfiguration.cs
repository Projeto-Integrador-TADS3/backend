namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ProposalEditLockModelConfiguration : IEntityTypeConfiguration<ProposalEditLockModel>
{
    public void Configure(EntityTypeBuilder<ProposalEditLockModel> builder)
    {
        builder.ToTable("ProposalEditLocks");
        builder.HasKey(x => x.Code);
        builder.Property(x => x.Code).HasMaxLength(40);
        builder.Property(x => x.ProposalId).IsRequired();
        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.UserName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.AcquiredAt).IsRequired();
        builder.Property(x => x.ExpiresAt).IsRequired();
    }
}
