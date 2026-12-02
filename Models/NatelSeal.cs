namespace Models;

using Models.Enums;

/// <summary>
/// Regras do selo Anatel (antes chamado de NATEL no sistema). O selo vem do equipamento:
/// equipamento acreditado gera serviços "Acreditado" e a proposta recebe o selo automaticamente.
/// A classificação "Rastreável" só existe em propostas antigas.
/// </summary>
public static class NatelSeal
{
    public const string MixedClassificationMessage =
        "Uma proposta não pode misturar serviços Rastreáveis e Acreditados (selo Anatel). " +
        "Separe os serviços em propostas diferentes.";

    /// <summary>
    /// Devolve a classificação comum aos serviços informados, ou null se nenhum for classificado.
    /// Serviços sem classificação não entram na conta; a mistura de Rastreável com Acreditado lança erro.
    /// </summary>
    public static ServiceClassification? Resolve(IEnumerable<ServiceClassification?> classifications)
    {
        ArgumentNullException.ThrowIfNull(classifications);

        var distinct = classifications
            .Where(c => c.HasValue)
            .Select(c => c!.Value)
            .Distinct()
            .ToList();

        return distinct.Count switch
        {
            0 => null,
            1 => distinct[0],
            _ => throw new ArgumentException(MixedClassificationMessage)
        };
    }

    public static string Label(ServiceClassification classification) => classification switch
    {
        ServiceClassification.Rastreavel => "Rastreável",
        ServiceClassification.Acreditado => "Acreditado",
        _ => throw new ArgumentOutOfRangeException(nameof(classification))
    };

    /// <summary>Modelo pré-preenchido da proposta conforme a classificação.</summary>
    public static NatelTemplate Template(ServiceClassification classification) => classification switch
    {
        ServiceClassification.Rastreavel => new NatelTemplate(
            "Selo Anatel — Serviço Rastreável",
            "Os serviços desta proposta são rastreáveis: os resultados serão emitidos com a cadeia de " +
            "rastreabilidade metrológica dos padrões e métodos utilizados, e o relatório receberá o selo Anatel " +
            "na modalidade Rastreável."),
        ServiceClassification.Acreditado => new NatelTemplate(
            "Selo Anatel — Equipamento Acreditado",
            "A proposta inclui equipamento acreditado: os ensaios e calibrações desses itens são executados " +
            "sob acreditação, e o relatório receberá o selo Anatel."),
        _ => throw new ArgumentOutOfRangeException(nameof(classification))
    };
}

public record NatelTemplate(string Title, string Statement);
