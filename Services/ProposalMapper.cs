namespace Services;

using System.Security.Claims;
using DTOs;
using Models;
using Models.Enums;
using Queries;
using Utils;

public static class ProposalMapper
{
    public static ProposalDto ToDto(ProposalModel proposal, ClaimsPrincipal user)
    {
        decimal? Money(decimal value) => PriceRedaction.Redact(value, user);
        var canSeePrices = PriceRedaction.CanSeePrices(user);

        return new ProposalDto
        {
            Id = proposal.Id,
            Code = proposal.Code,
            Revision = proposal.Revision,
            DisplayCode = proposal.DisplayCode,
            IsCurrentRevision = proposal.IsCurrentRevision,
            PreviousRevisionId = proposal.PreviousRevisionId,
            SupersededByProposalId = proposal.SupersededByProposalId,
            SupersededAt = proposal.SupersededAt,
            RevisionReason = proposal.RevisionReason,
            ClientId = proposal.CompanyId,
            UserId = proposal.UserId,
            UserName = proposal.User?.Name ?? string.Empty,
            Status = proposal.Status,
            Stage = proposal.Stage,
            CreatedAt = proposal.CreatedAt,
            UpdatedAt = proposal.UpdatedAt,
            ApprovedAt = proposal.ApprovedAt,
            DecidedAt = proposal.DecidedAt,
            MaxDeadlineDays = proposal.MaxDeadlineDays,
            ExpectedDeliveryAt = proposal.ExpectedDeliveryAt,
            Notes = proposal.Notes,
            Client = new ProposalClientSnapshotDto
            {
                Name = proposal.ClientName,
                TradeName = proposal.ClientTradeName,
                Cnpj = proposal.ClientCnpj,
                StateRegistration = proposal.ClientStateRegistration,
                MunicipalRegistration = proposal.ClientMunicipalRegistration,
                Email = proposal.ClientEmail,
                Phone = proposal.ClientPhone,
                FullAddress = proposal.ClientFullAddress,
                City = proposal.ClientCity,
                State = proposal.ClientState,
                ClientVersion = proposal.ClientVersion,
                Contact = string.IsNullOrWhiteSpace(proposal.ContactName)
                    ? null
                    : new ProposalContactSnapshotDto
                    {
                        Id = proposal.ContactId,
                        Name = proposal.ContactName,
                        Email = proposal.ContactEmail,
                        Phone = proposal.ContactPhone,
                        Role = proposal.ContactRole
                    }
            },
            TotalPrice = Money(proposal.TotalPrice),
            TotalEquipmentQuantity = proposal.TotalEquipmentQuantity,
            TotalSampleQuantity = proposal.TotalSampleQuantity,
            LaboratoryId = proposal.LaboratoryId,
            LaboratoryName = proposal.LaboratoryName,
            RequestedAt = proposal.RequestedAt,
            ResponseDays = proposal.ResponseDays,
            Language = proposal.Language,
            ResultLanguage = proposal.ResultLanguage,
            CertificationBody = ToDto(proposal.CertificationBody),
            Natel = NatelMapper.ToDto(proposal.NatelClassification),
            Deliverables = proposal.Deliverables.ToList(),
            InternalValue = Money(proposal.InternalValue),
            SubcontractedValue = Money(proposal.SubcontractedValue),
            DiscountType = canSeePrices ? proposal.DiscountType : null,
            DiscountValue = Money(proposal.DiscountValue),
            DiscountAmount = Money(proposal.DiscountAmount),
            FinalPrice = Money(proposal.FinalPrice),
            PaymentMethod = canSeePrices ? proposal.PaymentMethod : null,
            Installments = canSeePrices ? proposal.Installments : null,
            PaymentNotes = canSeePrices ? proposal.PaymentNotes : null,
            PaymentTermsText = canSeePrices ? proposal.PaymentTermsText : null,
            Items = proposal.Items
                .OrderBy(i => i.Order)
                .Select(item => new ProposalItemDto
                {
                    Id = item.Id,
                    Order = item.Order,
                    EquipmentId = item.EquipmentId,
                    EquipmentVersion = item.EquipmentVersion,
                    EquipmentName = item.EquipmentName,
                    EquipmentModel = item.EquipmentModelName,
                    ManufacturerName = item.ManufacturerName,
                    Requirement = item.Requirement,
                    Scope = item.Scope,
                    TechnologyId = item.TechnologyId,
                    TechnologyName = item.TechnologyName,
                    TechnologyDescription = item.TechnologyDescription,
                    CriticalAnalysisId = item.CriticalAnalysisId,
                    CriticalAnalysisVersion = item.CriticalAnalysisVersion,
                    CriticalAnalysisTitle = item.CriticalAnalysisTitle,
                    CriticalAnalysisContent = item.CriticalAnalysisContent,
                    EngineerHours = item.EngineerHours,
                    TechnicianHours = item.TechnicianHours,
                    EquipmentQuantity = item.EquipmentQuantity,
                    SampleQuantity = item.SampleQuantity,
                    Subtotal = Money(item.Subtotal),
                    Services = item.Services
                        .OrderBy(s => s.Description)
                        .Select(s => new ProposalItemServiceDto
                        {
                            Id = s.Id,
                            ServiceId = s.ServiceId,
                            ServiceVersion = s.ServiceVersion,
                            Description = s.Description,
                            Type = s.Type,
                            Classification = s.Classification,
                            DeadlineDays = s.DeadlineDays,
                            UnitPrice = Money(s.PriceAtTime),
                            LineTotal = Money(s.LineTotal),
                            BasePriceAtTime = Money(s.BasePriceAtTime),
                            FinancialPriceAtTime = Money(s.FinancialPriceAtTime),
                            CommercialPriceAtTime = Money(s.CommercialPriceAtTime),
                            CommercialWeightAtTime = canSeePrices ? s.CommercialWeightAtTime : null,
                            RoleHours = s.GetRoleHours()
                                .Select(r => new ProposalRoleHourDto
                                {
                                    Role = r.Role,
                                    Hours = r.Hours,
                                    HourlyRate = Money(r.HourlyRate),
                                    BasePrice = Money(r.BasePrice)
                                })
                                .ToList()
                        })
                        .ToList()
                })
                .ToList(),
            Events = proposal.Events
                .OrderBy(e => e.CreatedAt)
                .Select(e => new ProposalEventDto
                {
                    Id = e.Id,
                    Type = e.Type.ToString(),
                    FromValue = e.FromValue,
                    ToValue = e.ToValue,
                    UserName = e.UserName,
                    CreatedAt = e.CreatedAt
                })
                .ToList()
        };
    }

    public static PublicProposalDto ToPublicDto(ProposalModel p, DateTime linkExpiresAt)
    {
        return new PublicProposalDto
        {
            DisplayCode = p.DisplayCode,
            IsCurrentRevision = p.IsCurrentRevision,
            Status = p.Status,
            Stage = p.Stage,
            CreatedAt = p.CreatedAt,
            ApprovedAt = p.ApprovedAt,
            LinkExpiresAt = linkExpiresAt,
            CanDecide = p.IsCurrentRevision && p.Status == ProposalStatus.Emitida,
            IssuedBy = p.User?.Name ?? string.Empty,
            IssuedByEmail = p.User?.Email ?? string.Empty,
            Revision = p.Revision,
            MaxDeadlineDays = p.MaxDeadlineDays,
            Notes = p.Notes,
            Client = new ProposalClientSnapshotDto
            {
                Name = p.ClientName,
                TradeName = p.ClientTradeName,
                Cnpj = p.ClientCnpj,
                StateRegistration = p.ClientStateRegistration,
                MunicipalRegistration = p.ClientMunicipalRegistration,
                Email = p.ClientEmail,
                Phone = p.ClientPhone,
                FullAddress = p.ClientFullAddress,
                City = p.ClientCity,
                State = p.ClientState,
                ClientVersion = p.ClientVersion,
                Contact = string.IsNullOrWhiteSpace(p.ContactName)
                    ? null
                    : new ProposalContactSnapshotDto { Name = p.ContactName, Email = p.ContactEmail, Phone = p.ContactPhone, Role = p.ContactRole }
            },
            TotalPrice = p.TotalPrice,
            DiscountAmount = p.DiscountAmount,
            FinalPrice = p.FinalPrice,
            PaymentTermsText = p.PaymentTermsText,
            LaboratoryName = p.LaboratoryName,
            RequestedAt = p.RequestedAt,
            Language = p.Language,
            ResultLanguage = p.ResultLanguage,
            Deliverables = p.Deliverables.ToList(),
            CertificationBodyName = p.CertificationBodyName,
            CertificationBodyReference = p.CertificationBodyReference,
            CertificationBodyContactName = p.CertificationBodyContactName,
            CertificationBodyContactEmail = p.CertificationBodyContactEmail,
            CertificationBodyContactPhone = p.CertificationBodyContactPhone,
            TotalEquipmentQuantity = p.TotalEquipmentQuantity,
            TotalSampleQuantity = p.TotalSampleQuantity,
            Items = p.Items.OrderBy(i => i.Order).Select(i => new PublicProposalItemDto
            {
                EquipmentName = i.EquipmentName,
                EquipmentModel = i.EquipmentModelName,
                ManufacturerName = i.ManufacturerName,
                Requirement = i.Requirement,
                Scope = i.Scope,
                TechnologyName = i.TechnologyName,
                TechnologyDescription = i.TechnologyDescription,
                EquipmentQuantity = i.EquipmentQuantity,
                SampleQuantity = i.SampleQuantity,
                Subtotal = i.Subtotal,
                Services = i.Services.OrderBy(s => s.Description).Select(s => new PublicProposalServiceDto
                {
                    Description = s.Description,
                    DeadlineDays = s.DeadlineDays,
                    UnitPrice = s.PriceAtTime,
                    LineTotal = s.LineTotal
                }).ToList()
            }).ToList()
        };
    }

    public static ProposalListItemDto ToListItem(ProposalRow r, ClaimsPrincipal user)
    {
        var today = BrazilTime.Today;
        var created = BrazilTime.ToLocal(r.CreatedAt).Date;
        var closedAt = r.DecidedAt;
        return new ProposalListItemDto
        {
            Id = r.Id,
            Code = r.Code,
            Revision = r.Revision,
            DisplayCode = r.DisplayCode,
            IsCurrentRevision = r.IsCurrentRevision,
            ClientId = r.ClientId,
            ClientName = r.ClientName,
            ClientTradeName = r.ClientTradeName,
            ClientCnpj = r.ClientCnpj,
            ClientCity = r.ClientCity,
            ClientState = r.ClientState,
            ContactName = r.ContactName,
            UserId = r.UserId,
            UserName = r.UserName,
            Status = r.Status,
            Stage = r.Stage,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt,
            ApprovedAt = r.ApprovedAt,
            DecidedAt = r.DecidedAt,
            ItemsCount = r.ItemsCount,
            TotalEquipmentQuantity = r.TotalEquipmentQuantity,
            TotalSampleQuantity = r.TotalSampleQuantity,
            EngineerHours = r.EngineerHours,
            TechnicianHours = r.TechnicianHours,
            MaxDeadlineDays = r.MaxDeadlineDays,
            ExpectedDeliveryAt = r.ExpectedDeliveryAt,
            AgeDays = Math.Max(0, ((closedAt.HasValue ? BrazilTime.ToLocal(closedAt.Value).Date : today) - created).Days),
            LaboratoryName = r.LaboratoryName,
            CertificationBodyName = r.CertificationBodyName,
            NatelClassification = r.NatelClassification,
            HasNatelSeal = r.NatelClassification.HasValue,
            Deliverables = ProposalModel.ParseDeliverables(r.DeliverableCodes).ToList(),
            RequestedAt = r.RequestedAt,
            ResponseDays = ProposalModel.ComputeResponseDays(r.RequestedAt, r.OriginalIssuedAt),
            TotalPrice = PriceRedaction.Redact(r.TotalPrice, user),
            FinalPrice = PriceRedaction.Redact(r.FinalPrice, user)
        };
    }

    public static ProposalCertificationBodyDto? ToDto(ProposalCertificationBodySnapshot? body) => body == null
        ? null
        : new ProposalCertificationBodyDto
        {
            Id = body.Id,
            Name = body.Name,
            Type = body.Type,
            ContactName = body.ContactName,
            ContactEmail = body.ContactEmail,
            ContactPhone = body.ContactPhone,
            Reference = body.Reference
        };

    public static ProposalRevisionSummaryDto ToRevisionSummary(ProposalModel p, ClaimsPrincipal user) => new()
    {
        Id = p.Id,
        Revision = p.Revision,
        DisplayCode = p.DisplayCode,
        Status = p.Status,
        Stage = p.Stage,
        IsCurrentRevision = p.IsCurrentRevision,
        RevisionReason = p.RevisionReason,
        CreatedAt = p.CreatedAt,
        UserName = p.User?.Name ?? string.Empty,
        SupersededAt = p.SupersededAt,
        TotalPrice = PriceRedaction.Redact(p.TotalPrice, user),
        FinalPrice = PriceRedaction.Redact(p.FinalPrice, user)
    };
}
