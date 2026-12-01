namespace Models.Enums;

/// <summary>
/// Classificação do serviço para o selo NATEL.
/// Rastreável: o resultado é rastreado formalmente (cadeia de rastreabilidade).
/// Acreditado: o laboratório assume a responsabilidade sobre o que foi feito, sem rastreabilidade formal.
/// Uma mesma proposta não pode misturar as duas classificações.
/// </summary>
public enum ServiceClassification
{
    Rastreavel = 1,
    Acreditado = 2
}
