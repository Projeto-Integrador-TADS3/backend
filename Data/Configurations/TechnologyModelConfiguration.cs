namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class TechnologyModelConfiguration : IEntityTypeConfiguration<TechnologyModel>
{
    public void Configure(EntityTypeBuilder<TechnologyModel> builder)
    {
        builder.ToTable("Technologies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(TechnologyModel.NameMaxLength);
        builder.HasIndex(x => x.Name).IsUnique();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
