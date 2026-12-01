namespace BackendTests;

using Microsoft.Extensions.Caching.Memory;
using Models.Enums;
using Services.Analytics;
using Xunit;

public class AnalyticsTests
{
    private static readonly Guid ClientA = Guid.NewGuid();
    private static readonly Guid ClientB = Guid.NewGuid();

    // Datas ao meio-dia UTC para não cruzar a virada de dia no fuso de Brasília.
    private static AnalyticsProposalRow Row(Guid client, ProposalStatus status, decimal price, DateTime issued, DateTime? approved = null) =>
        new(Guid.NewGuid(), client, client == ClientA ? "Cliente A" : "Cliente B", status, issued, issued, approved, price);

    private static readonly DateTime D = new(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc);

    private static List<AnalyticsProposalRow> Rows() =>
    [
        Row(ClientA, ProposalStatus.Aprovada, 1000m, D, D.AddDays(10)),
        Row(ClientA, ProposalStatus.Aprovada, 500m, D, D.AddDays(40)),
        Row(ClientB, ProposalStatus.Aprovada, 3000m, D, D.AddDays(4)),
        Row(ClientB, ProposalStatus.Emitida, 200m, D),
        Row(ClientB, ProposalStatus.Reprovada, 300m, D),
        Row(ClientA, ProposalStatus.Emitida, 50m, D)
    ];

    [Fact]
    public void Propostas_por_status()
    {
        var result = AnalyticsCalculator.ProposalsByStatus(Rows());

        var approved = Assert.Single(result, r => r.Status == ProposalStatus.Aprovada);
        Assert.Equal(3, approved.Count);
        Assert.Equal(4500m, approved.TotalValue);
        Assert.Equal(2, result.Single(r => r.Status == ProposalStatus.Emitida).Count);
    }

    [Fact]
    public void Receita_por_mes_preenche_meses_vazios()
    {
        var result = AnalyticsCalculator.RevenueByPeriod(Rows(), AnalyticsPeriod.Month, new DateOnly(2026, 9, 1), new DateOnly(2026, 11, 30));

        Assert.Equal(3, result.Count);
        Assert.Equal(4000m, result[0].Revenue);
        Assert.Equal(2, result[0].ApprovedCount);
        Assert.Equal(500m, result[1].Revenue);
        Assert.Equal(0m, result[2].Revenue);
        Assert.Equal("09/2026", result[0].Label);
    }

    [Fact]
    public void Receita_por_semana_comeca_na_segunda()
    {
        var result = AnalyticsCalculator.RevenueByPeriod(Rows(), AnalyticsPeriod.Week, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 14));

        Assert.All(result, r => Assert.Equal(DayOfWeek.Monday, r.PeriodStart.DayOfWeek));
        Assert.Equal(new DateOnly(2026, 8, 31), result[0].PeriodStart);
        Assert.Equal(3000m, result[0].Revenue); // aprovada em 05/09
        Assert.Equal(1000m, result[1].Revenue); // aprovada em 11/09
    }

    [Fact]
    public void Receita_por_dia()
    {
        var result = AnalyticsCalculator.RevenueByPeriod(Rows(), AnalyticsPeriod.Day, new DateOnly(2026, 9, 5), new DateOnly(2026, 9, 5));

        var day = Assert.Single(result);
        Assert.Equal(3000m, day.Revenue);
    }

    [Fact]
    public void Top_clientes_por_receita_e_por_quantidade()
    {
        var byRevenue = AnalyticsCalculator.TopClients(Rows(), 10, rankByRevenue: true);
        Assert.Equal(ClientB, byRevenue[0].ClientId);
        Assert.Equal(3000m, byRevenue[0].ApprovedRevenue);

        var byCount = AnalyticsCalculator.TopClients(Rows(), 1, rankByRevenue: false);
        var top = Assert.Single(byCount);
        Assert.Equal(ClientA, top.ClientId);
        Assert.Equal(2, top.ApprovedCount);
        Assert.Equal(3, top.ProposalCount);
    }

    [Fact]
    public void Top_servicos()
    {
        var s1 = Guid.NewGuid();
        var s2 = Guid.NewGuid();
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        var lines = new List<AnalyticsServiceLineRow>
        {
            new(p1, s1, "Ensaio EMC", ServiceType.Interno, 2, 200m, ProposalStatus.Aprovada),
            new(p2, s1, "Ensaio EMC", ServiceType.Interno, 1, 100m, ProposalStatus.Emitida),
            new(p1, s2, "Segurança elétrica", ServiceType.Externo, 1, 900m, ProposalStatus.Aprovada)
        };

        var byCount = AnalyticsCalculator.TopServices(lines, 10, rankByRevenue: false);
        Assert.Equal(s1, byCount[0].ServiceId);
        Assert.Equal(2, byCount[0].ProposalCount);
        Assert.Equal(3, byCount[0].Quantity);
        Assert.Equal(1, byCount[0].ApprovedCount);
        Assert.Equal(300m, byCount[0].TotalValue);
        Assert.Equal(200m, byCount[0].ApprovedValue);

        var byRevenue = AnalyticsCalculator.TopServices(lines, 10, rankByRevenue: true);
        Assert.Equal(s2, byRevenue[0].ServiceId);
    }

    [Fact]
    public void Tempo_medio_de_fechamento()
    {
        var result = AnalyticsCalculator.AverageDealTime(Rows());

        Assert.Equal(3, result.ApprovedCount);
        Assert.Equal(18d, result.AverageDays);
        Assert.Equal(10d, result.MedianDays);
        Assert.Equal(4d, result.MinDays);
        Assert.Equal(40d, result.MaxDays);
    }

    [Fact]
    public void Tempo_medio_sem_aprovadas_e_nulo()
    {
        var result = AnalyticsCalculator.AverageDealTime([Row(ClientA, ProposalStatus.Emitida, 1m, D)]);

        Assert.Equal(0, result.ApprovedCount);
        Assert.Null(result.AverageDays);
    }

    [Fact]
    public async Task Cache_reaproveita_resultado_e_e_invalidado()
    {
        var cache = new AnalyticsCache(new MemoryCache(new MemoryCacheOptions()));
        var calls = 0;
        Task<List<int>> Factory() { calls++; return Task.FromResult(new List<int> { calls }); }

        await cache.GetOrCreateAsync("k", Factory);
        await cache.GetOrCreateAsync("k", Factory);
        Assert.Equal(1, calls);

        cache.Invalidate();
        var fresh = await cache.GetOrCreateAsync("k", Factory);
        Assert.Equal(2, calls);
        Assert.Equal(2, fresh[0]);
    }
}
