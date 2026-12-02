namespace Utils;

/// <summary>
/// Quem mantém os cadastros técnicos (equipamento, serviço, fabricante, laboratório e organismo).
/// O Comercial só visualiza esses cadastros e edita apenas a seção de preço do serviço.
/// </summary>
public static class CatalogRoles
{
    public const string Editors = "Engenheiro,Admin";
}
