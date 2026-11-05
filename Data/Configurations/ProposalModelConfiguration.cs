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

        // Índices dos filtros/painéis: revisão atual por emissão, aprovadas por data, etapa e prazo.
        builder.HasIndex(x => new { x.SupersededByProposalId, x.CreatedAt });
        builder.HasIndex(x => new { x.Status, x.ApprovedAt });
        builder.HasIndex(x => x.Stage);
        builder.HasIndex(x => x.ExpectedDeliveryAt);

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

        builder.Ignore(x => x.IsCurrentRevision);
        builder.Ignore(x => x.DisplayCode);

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
