namespace Models;

using Models.Enums;

/// <summary>
/// Regras do selo NATEL: classificação única por proposta e modelo de texto pré-preenchido.
/// </summary>
public static class NatelSeal
{
    public const string MixedClassificationMessage =
        "Uma proposta não pode misturar serviços Rastreáveis e Acreditados (selo NATEL). " +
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
            "Selo NATEL — Serviço Rastreável",
            "Os serviços desta proposta são rastreáveis: os resultados serão emitidos com a cadeia de " +
            "rastreabilidade metrológica dos padrões e métodos utilizados, e o relatório receberá o selo NATEL " +
            "na modalidade Rastreável."),
        ServiceClassification.Acreditado => new NatelTemplate(
            "Selo NATEL — Serviço Acreditado",
            "Os serviços desta proposta são acreditados: o laboratório assume a responsabilidade técnica " +
            "sobre os ensaios executados, sem rastreabilidade formal dos resultados, e o relatório receberá o " +
            "selo NATEL na modalidade Acreditado."),
        _ => throw new ArgumentOutOfRangeException(nameof(classification))
    };
}

public record NatelTemplate(string Title, string Statement);
