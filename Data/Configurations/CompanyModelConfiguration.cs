namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class CompanyModelConfiguration : IEntityTypeConfiguration<CompanyModel>
{
    public void Configure(EntityTypeBuilder<CompanyModel> builder)
    {
        builder.ToTable("Companies");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Cnpj).IsRequired().HasMaxLength(18);
        builder.Property(x => x.Address).IsRequired().HasMaxLength(255);
        builder.Property(x => x.TradeName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.StateRegistration).IsRequired().HasMaxLength(30);
        builder.Property(x => x.MunicipalRegistration).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(180);
        builder.Property(x => x.Phone).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Website).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Segment).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ZipCode).IsRequired().HasMaxLength(10);
        builder.Property(x => x.Street).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Number).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Complement).IsRequired().HasMaxLength(120);
        builder.Property(x => x.District).IsRequired().HasMaxLength(120);
        builder.Property(x => x.City).IsRequired().HasMaxLength(120);
        builder.Property(x => x.State).IsRequired().HasMaxLength(2);
        builder.Property(x => x.Notes).IsRequired().HasColumnType("longtext");
        builder.Property(x => x.DefaultPaymentTerms).IsRequired().HasMaxLength(300).HasDefaultValue(string.Empty);
        builder.Property(x => x.Version).IsRequired().HasDefaultValue(1);

        builder.Ignore(x => x.FullAddress);
        builder.Ignore(x => x.PrimaryContact);
        builder.Ignore(x => x.EffectiveEmail);
        builder.Ignore(x => x.EffectivePhone);

        builder.HasIndex(x => x.Cnpj).IsUnique();

        builder.HasMany(x => x.Contacts)
            .WithOne(x => x.Company)
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Proposals)
            .WithOne(x => x.Company)
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
