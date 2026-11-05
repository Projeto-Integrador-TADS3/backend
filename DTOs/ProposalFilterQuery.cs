namespace DTOs;

using Models.Enums;

/// <summary>
/// Filtros compartilhados pela listagem, exportação e dashboards de propostas.
/// Datas são dias no horário de Brasília (yyyy-MM-dd). "to" é inclusivo.
/// year+month tem precedência sobre from/to.
/// </summary>
public class ProposalFilterQuery
{
    public Guid? ClientId { get; set; }
    public Guid? UserId { get; set; }
    public List<ProposalStatus>? Status { get; set; }
    public List<ProposalStage>? Stage { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
    public string? Search { get; set; }
    public Guid? EquipmentId { get; set; }
    public bool IncludeSuperseded { get; set; }

    /// <summary>Retorna a mensagem de erro de validação, ou null.</summary>
    public string? Validate()
    {
        if (Month is < 1 or > 12) return "Mês deve estar entre 1 e 12.";
        if (Year is < 2000 or > 9999) return "Ano inválido.";
        if (Month.HasValue && !Year.HasValue) return "Informe o ano ao filtrar por mês.";
        if (From.HasValue && To.HasValue && From.Value.Date > To.Value.Date)
            return "A data inicial não pode ser posterior à data final.";
        return null;
    }

    /// <summary>Intervalo [início, fim) em UTC, ou nulls quando não há filtro de data.</summary>
    public (DateTime? StartUtc, DateTime? EndUtc) ResolveRangeUtc()
    {
        if (Year.HasValue)
        {
            var start = Month.HasValue ? new DateTime(Year.Value, Month.Value, 1) : new DateTime(Year.Value, 1, 1);
            var end = Month.HasValue ? start.AddMonths(1) : start.AddYears(1);
            return (Utils.BrazilTime.StartOfLocalDayUtc(start), Utils.BrazilTime.StartOfLocalDayUtc(end));
        }

        return (
            From.HasValue ? Utils.BrazilTime.StartOfLocalDayUtc(From.Value) : null,
            To.HasValue ? Utils.BrazilTime.StartOfLocalDayUtc(To.Value.Date.AddDays(1)) : null);
    }
}

public class ProposalListQuery : ProposalFilterQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    /// <summary>createdAt | -createdAt | client | -client | value | -value | delivery | -delivery | status | code</summary>
    public string? Sort { get; set; }
}
