namespace Configuration;

/// <summary>
/// Onde ficam os arquivos enviados (hoje, as fotos de equipamento).
/// <c>S3</c> usa o bucket de <see cref="AwsSettings"/>; <c>Local</c> grava numa pasta do servidor
/// e serve os arquivos por URLs assinadas (útil em desenvolvimento, sem depender de credenciais AWS).
/// </summary>
public class StorageSettings
{
    public const string ProviderS3 = "S3";
    public const string ProviderLocal = "Local";

    public string Provider { get; init; } = ProviderS3;

    /// <summary>Pasta onde o provedor Local grava os arquivos (relativa ao diretório da aplicação ou absoluta).</summary>
    public string LocalPath { get; init; } = "storage";

    /// <summary>
    /// Endereço público da API usado nas URLs do provedor Local (ex.: <c>https://api.easy.com.br</c>).
    /// Vazio usa o endereço da própria requisição.
    /// </summary>
    public string PublicBaseUrl { get; init; } = string.Empty;

    /// <summary>Validade das URLs assinadas do provedor Local.</summary>
    public int SignedUrlExpiryMinutes { get; init; } = 60;
}
