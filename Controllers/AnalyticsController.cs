namespace Controllers;

using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Analytics;
using Utils;

/// <summary>
/// Métricas e agregações para o dashboard. Considera apenas a revisão atual de cada proposta.
/// Resultados ficam em cache por 5 minutos e são invalidados quando qualquer proposta muda.
/// Valores monetários só aparecem para Comercial/Admin.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private const int MaxLimit = 50;
    private readonly AnalyticsService _analytics;

    public AnalyticsController(AnalyticsService analytics)
    {
        _analytics = analytics;
    }

    /// <summary>Quantidade e valor final das propostas por status (filtro opcional pela data de criação).</summary>
    [HttpGet("proposals-by-status")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<AnalyticsStatusItemDto>))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<IEnumerable<AnalyticsStatusItemDto>>> ProposalsByStatus(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (InvalidRange(from, to) is { } error) return error;

        var rows = await _analytics.GetProposalsAsync(from, to);
        return Ok(AnalyticsCalculator.ProposalsByStatus(rows).Select(x => new AnalyticsStatusItemDto
        {
            Status = x.Status,
            Label = x.Status.ToString(),
            Count = x.Count,
            TotalValue = PriceRedaction.Redact(x.TotalValue, User)
        }));
    }

    /// <summary>
    /// Receita aprovada por período (data de aprovação, fuso de Brasília). <c>period</c>: day, week ou month (padrão).
    /// Sem datas: últimos 30 dias (day), 12 semanas (week) ou 12 meses (month). Máximo de 400 períodos.
    /// </summary>
    [HttpGet("revenue-by-period")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<AnalyticsRevenuePeriodDto>))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<IEnumerable<AnalyticsRevenuePeriodDto>>> RevenueByPeriod(
        [FromQuery] string? period,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (!TryParsePeriod(period, out var parsed))
        {
            return BadRequest(new { message = "Período inválido. Use day, week ou month." });
        }

        if (InvalidRange(from, to) is { } error) return error;

        var end = to ?? DateOnly.FromDateTime(BrazilTime.Today);
        var start = from ?? parsed switch
        {
            AnalyticsPeriod.Day => end.AddDays(-29),
            AnalyticsPeriod.Week => end.AddDays(-7 * 11),
            _ => end.AddMonths(-11)
        };
        start = AnalyticsCalculator.PeriodStart(start, parsed);

        if (start > end)
        {
            return BadRequest(new { message = "A data final deve ser maior ou igual à inicial." });
        }

        var buckets = parsed switch
        {
            AnalyticsPeriod.Day => end.DayNumber - start.DayNumber + 1,
            AnalyticsPeriod.Week => (end.DayNumber - start.DayNumber) / 7 + 1,
            _ => (end.Year - start.Year) * 12 + end.Month - start.Month + 1
        };
        if (buckets > 400)
        {
            return BadRequest(new { message = "Intervalo grande demais para o período escolhido (máximo de 400 períodos)." });
        }

        var rows = await _analytics.GetApprovedAsync(start, end);
        return Ok(AnalyticsCalculator.RevenueByPeriod(rows, parsed, start, end).Select(x => new AnalyticsRevenuePeriodDto
        {
            PeriodStart = x.PeriodStart,
            Label = x.Label,
            ApprovedCount = x.ApprovedCount,
            Revenue = PriceRedaction.Redact(x.Revenue, User)
        }));
    }

    /// <summary>
    /// Clientes com mais negócios. Comercial/Admin: ordenado pela receita aprovada; demais: pela quantidade aprovada.
    /// </summary>
    [HttpGet("top-clients")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<AnalyticsTopClientDto>))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<IEnumerable<AnalyticsTopClientDto>>> TopClients(
        [FromQuery] int limit = 10,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        if (InvalidLimit(limit) is { } limitError) return limitError;
        if (InvalidRange(from, to) is { } error) return error;

        var rows = await _analytics.GetProposalsAsync(from, to);
        var canSeePrices = PriceRedaction.CanSeePrices(User);
        return Ok(AnalyticsCalculator.TopClients(rows, limit, canSeePrices).Select(x => new AnalyticsTopClientDto
        {
            ClientId = x.ClientId,
            ClientName = x.ClientName,
            ProposalCount = x.ProposalCount,
            ApprovedCount = x.ApprovedCount,
            ApprovedRevenue = PriceRedaction.Redact(x.ApprovedRevenue, User)
        }));
    }

    /// <summary>
    /// Serviços mais orçados. Comercial/Admin: ordenado pelo valor aprovado; demais: pela quantidade de propostas.
    /// </summary>
    [HttpGet("top-services")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<AnalyticsTopServiceDto>))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<IEnumerable<AnalyticsTopServiceDto>>> TopServices(
        [FromQuery] int limit = 10,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        if (InvalidLimit(limit) is { } limitError) return limitError;
        if (InvalidRange(from, to) is { } error) return error;

        var lines = await _analytics.GetServiceLinesAsync(from, to);
        var canSeePrices = PriceRedaction.CanSeePrices(User);
        return Ok(AnalyticsCalculator.TopServices(lines, limit, canSeePrices).Select(x => new AnalyticsTopServiceDto
        {
            ServiceId = x.ServiceId,
            Description = x.Description,
            Type = x.Type,
            ProposalCount = x.ProposalCount,
            Quantity = x.Quantity,
            ApprovedCount = x.ApprovedCount,
            TotalValue = PriceRedaction.Redact(x.TotalValue, User),
            ApprovedValue = PriceRedaction.Redact(x.ApprovedValue, User)
        }));
    }

    /// <summary>Tempo médio (e mediana, mínimo, máximo) em dias entre a emissão da Rev.00 e a aprovação.</summary>
    [HttpGet("average-deal-time")]
    [ProducesResponseType(statusCode: 200, type: typeof(AnalyticsDealTimeDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<AnalyticsDealTimeDto>> AverageDealTime(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (InvalidRange(from, to) is { } error) return error;

        var rows = await _analytics.GetProposalsAsync(from, to);
        var result = AnalyticsCalculator.AverageDealTime(rows);
        return Ok(new AnalyticsDealTimeDto
        {
            ApprovedCount = result.ApprovedCount,
            AverageDays = result.AverageDays,
            MedianDays = result.MedianDays,
            MinDays = result.MinDays,
            MaxDays = result.MaxDays
        });
    }

    private static bool TryParsePeriod(string? value, out AnalyticsPeriod period)
    {
        period = AnalyticsPeriod.Month;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        return Enum.TryParse(value.Trim(), ignoreCase: true, out period) && Enum.IsDefined(period);
    }

    private ActionResult? InvalidRange(DateOnly? from, DateOnly? to) =>
        from.HasValue && to.HasValue && to < from
            ? BadRequest(new { message = "A data final deve ser maior ou igual à inicial." })
            : null;

    private ActionResult? InvalidLimit(int limit) =>
        limit is < 1 or > MaxLimit
            ? BadRequest(new { message = $"limit deve estar entre 1 e {MaxLimit}." })
            : null;
}
