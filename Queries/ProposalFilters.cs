namespace Queries;

using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;

public static class ProposalFilters
{
    public static IQueryable<ProposalModel> ApplyFilters(this IQueryable<ProposalModel> query, ProposalFilterQuery filter, bool applyDates = true)
    {
        if (!filter.IncludeSuperseded)
        {
            query = query.Where(p => p.SupersededByProposalId == null);
        }

        if (filter.ClientId.HasValue)
        {
            query = query.Where(p => p.CompanyId == filter.ClientId.Value);
        }

        if (filter.UserId.HasValue)
        {
            query = query.Where(p => p.UserId == filter.UserId.Value);
        }

        if (filter.Status is { Count: > 0 } statuses)
        {
            query = query.Where(p => statuses.Contains(p.Status));
        }

        if (filter.Stage is { Count: > 0 } stages)
        {
            query = query.Where(p => stages.Contains(p.Stage));
        }

        if (filter.LaboratoryId.HasValue)
        {
            query = query.Where(p => p.LaboratoryId == filter.LaboratoryId.Value);
        }

        if (filter.CertificationBodyId.HasValue)
        {
            query = query.Where(p => p.CertificationBodyId == filter.CertificationBodyId.Value);
        }

        if (filter.Deliverable is { Count: > 0 } deliverables)
        {
            foreach (var code in deliverables.Distinct().Select(d => $",{(int)d},"))
            {
                query = query.Where(p => p.DeliverableCodes.Contains(code));
            }
        }

        if (filter.EquipmentId.HasValue)
        {
            var equipmentId = filter.EquipmentId.Value;
            query = query.Where(p => p.Items.Any(i => i.EquipmentId == equipmentId));
        }

        var (start, end) = applyDates ? filter.ResolveRangeUtc() : (null, null);
        if (start.HasValue)
        {
            query = query.Where(p => p.CreatedAt >= start.Value);
        }

        if (end.HasValue)
        {
            query = query.Where(p => p.CreatedAt < end.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // A collation do banco (utf8mb4_0900_ai_ci) já compara sem maiúsculas/acentos.
            var term = filter.Search.Trim();
            var digits = new string(term.Where(char.IsDigit).ToArray());
            query = query.Where(p =>
                p.Code.Contains(term)
                || p.ClientName.Contains(term)
                || p.ClientTradeName.Contains(term)
                || (digits.Length >= 3 && p.ClientCnpj.Replace(".", "").Replace("/", "").Replace("-", "").Contains(digits))
                || p.ContactName.Contains(term)
                || p.CertificationBodyName.Contains(term)
                || p.CertificationBodyReference.Contains(term)
                || (p.User != null && p.User.Name.Contains(term))
                || p.Items.Any(i => i.EquipmentName.Contains(term) || i.EquipmentModelName.Contains(term)));
        }

        return query;
    }

    public static IQueryable<ProposalModel> Sort(this IQueryable<ProposalModel> query, string? sort, bool canSeePrices)
    {
        return (sort ?? "-createdAt") switch
        {
            "createdAt" => query.OrderBy(p => p.CreatedAt),
            "client" => query.OrderBy(p => p.ClientName).ThenByDescending(p => p.CreatedAt),
            "-client" => query.OrderByDescending(p => p.ClientName).ThenByDescending(p => p.CreatedAt),
            "value" when canSeePrices => query.OrderBy(p => p.FinalPrice),
            "-value" when canSeePrices => query.OrderByDescending(p => p.FinalPrice),
            "status" => query.OrderBy(p => p.Status).ThenByDescending(p => p.CreatedAt),
            "code" => query.OrderBy(p => p.Code).ThenBy(p => p.Revision),
            "-code" => query.OrderByDescending(p => p.Code).ThenByDescending(p => p.Revision),
            "delivery" => query.OrderBy(p => p.ExpectedDeliveryAt == null).ThenBy(p => p.ExpectedDeliveryAt),
            "-delivery" => query.OrderBy(p => p.ExpectedDeliveryAt == null).ThenByDescending(p => p.ExpectedDeliveryAt),
            "quantity" => query.OrderBy(p => p.TotalEquipmentQuantity),
            "-quantity" => query.OrderByDescending(p => p.TotalEquipmentQuantity),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };
    }

    public static IQueryable<ProposalModel> WithDetails(this IQueryable<ProposalModel> query) =>
        query
            .Include(p => p.User)
            .Include(p => p.Items).ThenInclude(i => i.Services)
            .Include(p => p.Events)
            .AsSplitQuery();

    public static IQueryable<ProposalRow> SelectRows(this IQueryable<ProposalModel> query) =>
        query.Select(p => new ProposalRow
        {
            Id = p.Id,
            Code = p.Code,
            Revision = p.Revision,
            IsCurrentRevision = p.SupersededByProposalId == null,
            ClientId = p.CompanyId,
            ClientName = p.ClientName,
            ClientTradeName = p.ClientTradeName,
            ClientCnpj = p.ClientCnpj,
            ClientCity = p.ClientCity,
            ClientState = p.ClientState,
            ContactName = p.ContactName,
            UserId = p.UserId,
            UserName = p.User != null ? p.User.Name : string.Empty,
            Status = p.Status,
            Stage = p.Stage,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            ApprovedAt = p.ApprovedAt,
            DecidedAt = p.DecidedAt,
            ExpectedDeliveryAt = p.ExpectedDeliveryAt,
            ItemsCount = p.Items.Count,
            TotalEquipmentQuantity = p.TotalEquipmentQuantity,
            TotalSampleQuantity = p.TotalSampleQuantity,
            EngineerHours = p.Items.Sum(i => (decimal?)i.EngineerHours) ?? 0m,
            TechnicianHours = p.Items.Sum(i => (decimal?)i.TechnicianHours) ?? 0m,
            MaxDeadlineDays = p.MaxDeadlineDays,
            TotalPrice = p.TotalPrice,
            FinalPrice = p.FinalPrice,
            InternalValue = p.InternalValue,
            SubcontractedValue = p.SubcontractedValue,
            DiscountAmount = p.DiscountAmount,
            PaymentTermsText = p.PaymentTermsText,
            LaboratoryName = p.LaboratoryName,
            CertificationBodyName = p.CertificationBodyName,
            NatelClassification = p.NatelClassification,
            CertificationBodyReference = p.CertificationBodyReference,
            DeliverableCodes = p.DeliverableCodes,
            RequestedAt = p.RequestedAt,
            OriginalIssuedAt = p.OriginalIssuedAt
        });
}

public class ProposalRow
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public int Revision { get; set; }
    public bool IsCurrentRevision { get; set; }
    public Guid ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string ClientTradeName { get; set; } = string.Empty;
    public string ClientCnpj { get; set; } = string.Empty;
    public string ClientCity { get; set; } = string.Empty;
    public string ClientState { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Models.Enums.ProposalStatus Status { get; set; }
    public Models.Enums.ProposalStage Stage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime? ExpectedDeliveryAt { get; set; }
    public int ItemsCount { get; set; }
    public int TotalEquipmentQuantity { get; set; }
    public int TotalSampleQuantity { get; set; }
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    public int MaxDeadlineDays { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal FinalPrice { get; set; }
    public decimal InternalValue { get; set; }
    public decimal SubcontractedValue { get; set; }
    public decimal DiscountAmount { get; set; }
    public string PaymentTermsText { get; set; } = string.Empty;
    public string LaboratoryName { get; set; } = string.Empty;
    public string CertificationBodyName { get; set; } = string.Empty;
    public Models.Enums.ServiceClassification? NatelClassification { get; set; }
    public string CertificationBodyReference { get; set; } = string.Empty;
    public string DeliverableCodes { get; set; } = string.Empty;
    public DateOnly? RequestedAt { get; set; }
    public DateTime OriginalIssuedAt { get; set; }

    public string DisplayCode => Models.ProposalModel.FormatDisplayCode(Code, Revision);

    public bool IsOpenExecution => Status == Models.Enums.ProposalStatus.Aprovada && Stage != Models.Enums.ProposalStage.Concluida;
}
