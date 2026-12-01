namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class DocumentLogoModelConfiguration : IEntityTypeConfiguration<DocumentLogoModel>
{
    public void Configure(EntityTypeBuilder<DocumentLogoModel> builder)
    {
        builder.ToTable("DocumentLogos");
        builder.HasKey(x => x.Sha256);
        builder.Property(x => x.Sha256).HasMaxLength(64).ValueGeneratedNever();
        builder.Property(x => x.ContentType).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Data).IsRequired().HasColumnType("longblob");
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Ignore(x => x.DataUrl);
    }
}
