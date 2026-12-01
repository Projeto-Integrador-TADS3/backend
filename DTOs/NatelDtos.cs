namespace DTOs;

using Models.Enums;

/// <summary>Selo NATEL de uma proposta (ou de uma seleção de serviços).</summary>
public class NatelSealDto
{
    /// <summary>true quando a proposta tem serviços classificados (todos com a mesma classificação).</summary>
    public bool HasSeal { get; set; }
    /// <summary>1 = Rastreável, 2 = Acreditado; null = sem selo.</summary>
    public ServiceClassification? Classification { get; set; }
    /// <summary>"Rastreável", "Acreditado" ou vazio.</summary>
    public string Label { get; set; } = string.Empty;
    /// <summary>Modelo pré-preenchido conforme a classificação; null quando não há selo.</summary>
    public NatelTemplateDto? Template { get; set; }
}

public class NatelTemplateDto
{
    public string Title { get; set; } = string.Empty;
    public string Statement { get; set; } = string.Empty;
}
