namespace Services;

using System.Security.Claims;
using DTOs;
using Models;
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
            TotalPrice = PriceRedaction.Redact(r.TotalPrice, user)
        };
    }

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
        TotalPrice = PriceRedaction.Redact(p.TotalPrice, user)
    };
}
