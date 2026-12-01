namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ProposalDocumentSettingsModelConfiguration : IEntityTypeConfiguration<ProposalDocumentSettingsModel>
{
    public void Configure(EntityTypeBuilder<ProposalDocumentSettingsModel> builder)
    {
        builder.ToTable("ProposalDocumentSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LegalName).IsRequired().HasMaxLength(160);
        builder.Property(x => x.TradeName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Cnpj).IsRequired().HasMaxLength(18);
        builder.Property(x => x.StateRegistration).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Address).IsRequired().HasMaxLength(255);
        builder.Property(x => x.Phone).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(180);
        builder.Property(x => x.Website).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Accreditation).IsRequired().HasMaxLength(300);
        builder.Property(x => x.ValidityDays).IsRequired();
        builder.Property(x => x.TextsJson).IsRequired().HasColumnType("longtext");
        builder.Property(x => x.SignatoriesJson).IsRequired().HasColumnType("longtext");
        builder.Property(x => x.UpdatedByName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
        builder.Ignore(x => x.Texts);
        builder.Ignore(x => x.Signatories);
        // Duas gravações simultâneas do modelo: a segunda falha (409) em vez de sobrescrever a primeira.
        builder.Property(x => x.Version).IsRequired().HasDefaultValue(1).IsConcurrencyToken();
        builder.Property(x => x.LogoSha256).IsRequired().HasMaxLength(64).HasDefaultValue(string.Empty);
        builder.Property(x => x.SealSha256).IsRequired().HasMaxLength(64).HasDefaultValue(string.Empty);
        builder.Property(x => x.InmetroSealSha256).IsRequired().HasMaxLength(64).HasDefaultValue(string.Empty);
        builder.Property(x => x.SealImageOnly).IsRequired().HasDefaultValue(false);
        builder.Ignore(x => x.IsConfigured);
        builder.Ignore(x => x.HasLogo);
        builder.Ignore(x => x.HasSeal);
        builder.Ignore(x => x.HasInmetroSeal);
        builder.Ignore(x => x.HasAnySealImage);
    }
}
