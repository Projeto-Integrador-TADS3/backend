namespace DTOs;

using Models.Enums;
using Utils;

public class AnalyticsStatusItemDto
{
    public ProposalStatus Status { get; set; }
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    [Money]
    public decimal? TotalValue { get; set; }
}

public class AnalyticsRevenuePeriodDto
{
    /// <summary>Início do período no fuso de Brasília (dia, segunda-feira da semana ou 1º dia do mês).</summary>
    public DateOnly PeriodStart { get; set; }
    public string Label { get; set; } = string.Empty;
    /// <summary>Propostas aprovadas no período (data de aprovação).</summary>
    public int ApprovedCount { get; set; }
    [Money]
    public decimal? Revenue { get; set; }
}

public class AnalyticsTopClientDto
{
    public Guid ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int ProposalCount { get; set; }
    public int ApprovedCount { get; set; }
    [Money]
    public decimal? ApprovedRevenue { get; set; }
}

public class AnalyticsTopServiceDto
{
    public Guid ServiceId { get; set; }
    public string Description { get; set; } = string.Empty;
    public ServiceType Type { get; set; }
    /// <summary>Em quantas propostas (revisão atual) o serviço aparece.</summary>
    public int ProposalCount { get; set; }
    /// <summary>Soma das quantidades de equipamentos em que o serviço foi orçado.</summary>
    public int Quantity { get; set; }
    public int ApprovedCount { get; set; }
    [Money]
    public decimal? TotalValue { get; set; }
    [Money]
    public decimal? ApprovedValue { get; set; }
}

public class AnalyticsDealTimeDto
{
    /// <summary>Propostas aprovadas consideradas no cálculo.</summary>
    public int ApprovedCount { get; set; }
    /// <summary>Dias corridos entre a emissão da Rev.00 e a aprovação.</summary>
    public double? AverageDays { get; set; }
    public double? MedianDays { get; set; }
    public double? MinDays { get; set; }
    public double? MaxDays { get; set; }
}
