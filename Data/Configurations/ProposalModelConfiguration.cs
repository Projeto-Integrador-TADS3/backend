namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ProposalModelConfiguration : IEntityTypeConfiguration<ProposalModel>
{
    public void Configure(EntityTypeBuilder<ProposalModel> builder)
    {
        builder.ToTable("Proposals");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.CompanyId)
            .IsRequired();

        builder.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(40);

        builder.HasIndex(x => new { x.Code, x.Revision })
            .IsUnique();
        builder.HasIndex(x => x.Code);

        builder.Property(x => x.DecidedAt).IsRequired(false);
        builder.Property(x => x.MaxDeadlineDays).IsRequired();
        builder.Property(x => x.ExpectedDeliveryAt).IsRequired(false);

        builder.HasIndex(x => new { x.SupersededByProposalId, x.CreatedAt });
        builder.HasIndex(x => new { x.Status, x.ApprovedAt });
        builder.HasIndex(x => x.Stage);
        builder.HasIndex(x => x.ExpectedDeliveryAt);
        builder.HasIndex(x => new { x.SupersededByProposalId, x.Status, x.ApprovedAt });

        builder.Property(x => x.Revision).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.PreviousRevisionId).IsRequired(false);
        builder.Property(x => x.SupersededByProposalId).IsRequired(false);
        builder.Property(x => x.SupersededAt).IsRequired(false);
        builder.Property(x => x.RevisionReason).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Notes).IsRequired().HasColumnType("longtext");

        builder.Property(x => x.ClientName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ClientTradeName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ClientCnpj).IsRequired().HasMaxLength(18);
        builder.Property(x => x.ClientStateRegistration).IsRequired().HasMaxLength(30);
        builder.Property(x => x.ClientMunicipalRegistration).IsRequired().HasMaxLength(30);
        builder.Property(x => x.ClientEmail).IsRequired().HasMaxLength(180);
        builder.Property(x => x.ClientPhone).IsRequired().HasMaxLength(30);
        builder.Property(x => x.ClientFullAddress).IsRequired().HasMaxLength(500);
        builder.Property(x => x.ClientCity).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ClientState).IsRequired().HasMaxLength(2);
        builder.Property(x => x.ClientVersion).IsRequired();
        builder.Property(x => x.ContactId).IsRequired(false);
        builder.Property(x => x.ContactName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ContactEmail).IsRequired().HasMaxLength(180);
        builder.Property(x => x.ContactPhone).IsRequired().HasMaxLength(30);
        builder.Property(x => x.ContactRole).IsRequired().HasMaxLength(120);
        builder.Property(x => x.TotalEquipmentQuantity).IsRequired();
        builder.Property(x => x.TotalSampleQuantity).IsRequired();

        builder.Property(x => x.NatelClassification).IsRequired(false).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(x => x.HasNatelSeal);
        builder.Ignore(x => x.IsCurrentRevision);
        builder.Ignore(x => x.DisplayCode);
        builder.Ignore(x => x.Deliverables);
        builder.Ignore(x => x.CertificationBody);
        builder.Ignore(x => x.ResponseDays);

        builder.Property(x => x.LaboratoryId).IsRequired(false);
        builder.Property(x => x.LaboratoryName).IsRequired().HasMaxLength(120).HasDefaultValue(string.Empty);
        builder.HasOne<LaboratoryModel>()
            .WithMany()
            .HasForeignKey(x => x.LaboratoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.RequestedAt).IsRequired(false);
        builder.Property(x => x.OriginalIssuedAt).IsRequired();
        builder.Property(x => x.Language).IsRequired().HasConversion<string>().HasMaxLength(20)
            .HasDefaultValue(Models.Enums.ProposalLanguage.Portugues);
        builder.Property(x => x.ResultLanguage).IsRequired().HasConversion<string>().HasMaxLength(20)
            .HasDefaultValue(Models.Enums.ProposalLanguage.Portugues);

        builder.Property(x => x.CertificationBodyId).IsRequired(false);
        builder.HasOne<CertificationBodyModel>()
            .WithMany()
            .HasForeignKey(x => x.CertificationBodyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.CertificationBodyName).IsRequired().HasMaxLength(120).HasDefaultValue(string.Empty);
        builder.Property(x => x.CertificationBodyKind).IsRequired(false).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.CertificationBodyContactName).IsRequired().HasMaxLength(120).HasDefaultValue(string.Empty);
        builder.Property(x => x.CertificationBodyContactEmail).IsRequired().HasMaxLength(180).HasDefaultValue(string.Empty);
        builder.Property(x => x.CertificationBodyContactPhone).IsRequired().HasMaxLength(30).HasDefaultValue(string.Empty);
        builder.Property(x => x.CertificationBodyReference).IsRequired().HasMaxLength(200).HasDefaultValue(string.Empty);

        builder.Property(x => x.DeliverableCodes).IsRequired().HasMaxLength(40).HasDefaultValue(string.Empty);

        builder.Property(x => x.InternalValue).IsRequired().HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.SubcontractedValue).IsRequired().HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.DiscountType).IsRequired().HasConversion<string>().HasMaxLength(20)
            .HasDefaultValue(Models.Enums.DiscountType.Percentual);
        builder.Property(x => x.DiscountValue).IsRequired().HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.DiscountAmount).IsRequired().HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.FinalPrice).IsRequired().HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.PaymentMethod).IsRequired(false).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Installments).IsRequired(false);
        builder.Property(x => x.PaymentNotes).IsRequired().HasMaxLength(300).HasDefaultValue(string.Empty);
        builder.Property(x => x.PaymentTermsText).IsRequired().HasMaxLength(700).HasDefaultValue(string.Empty);
        builder.Property(x => x.DocumentSnapshotJson).IsRequired(false).HasColumnType("longtext");
        builder.Property(x => x.DocumentFrozenAt).IsRequired(false);
        builder.Property(x => x.DocumentOverrideJson).IsRequired(false).HasColumnType("longtext");
        builder.Property(x => x.SharedAt).IsRequired(false);
        builder.Ignore(x => x.DocumentOverride);

        builder.HasMany(x => x.Items)
            .WithOne(x => x.Proposal)
            .HasForeignKey(x => x.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Events)
            .WithOne(x => x.Proposal)
            .HasForeignKey(x => x.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Stage)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.TotalPrice)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(x => x.ApprovedAt)
            .IsRequired(false);

        builder.HasIndex(x => x.CompanyId);
        builder.HasIndex(x => x.UserId);

        builder.HasMany(x => x.ProposalServices)
            .WithOne(x => x.Proposal)
            .HasForeignKey(x => x.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);
    }
}
