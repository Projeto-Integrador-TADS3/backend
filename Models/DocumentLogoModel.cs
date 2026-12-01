namespace Models;

using System.Security.Cryptography;

/// <summary>Qual imagem do modelo está sendo enviada; só muda o texto das mensagens de erro.</summary>
public enum DocumentImageKind
{
    Logo,
    Seal,
    InmetroSeal
}

/// <summary>
/// Imagem do modelo (logo da empresa, selo Anatel ou selo Inmetro) guardada uma única vez por conteúdo (o hash é a chave).
/// O modelo e os documentos congelados das propostas só guardam o hash, então trocar de imagem ou congelar mil
/// propostas não repete os bytes. Logo e selos usam a mesma tabela e as mesmas regras (PNG ou JPG, até 256 KB).
/// </summary>
public class DocumentLogoModel
{
    public const int MaxBytes = 256 * 1024;

    private static readonly IReadOnlyDictionary<string, byte[]> Signatures = new Dictionary<string, byte[]>
    {
        ["image/png"] = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A },
        ["image/jpeg"] = new byte[] { 0xFF, 0xD8, 0xFF },
    };

    public string Sha256 { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public byte[] Data { get; private set; } = Array.Empty<byte>();
    public DateTime CreatedAt { get; private set; }

    private DocumentLogoModel()
    {
    }

    /// <summary>Confere o tipo pelo conteúdo do arquivo (não pelo nome nem pelo tipo informado) e o tamanho.</summary>
    public static DocumentLogoModel FromBytes(byte[] data, DocumentImageKind kind = DocumentImageKind.Logo)
    {
        ArgumentNullException.ThrowIfNull(data);

        var (ofImage, image) = kind switch
        {
            DocumentImageKind.Seal => ("do selo", "O selo"),
            DocumentImageKind.InmetroSeal => ("do selo do Inmetro", "O selo do Inmetro"),
            _ => ("da logo", "A logo")
        };

        if (data.Length == 0)
        {
            throw new ArgumentException($"O arquivo {ofImage} está vazio.");
        }

        if (data.Length > MaxBytes)
        {
            throw new ArgumentException($"{image} não pode passar de {MaxBytes / 1024} KB. Reduza a imagem e envie de novo.");
        }

        var contentType = Signatures
            .Where(entry => data.Length > entry.Value.Length && data.AsSpan(0, entry.Value.Length).SequenceEqual(entry.Value))
            .Select(entry => entry.Key)
            .FirstOrDefault()
            ?? throw new ArgumentException($"{image} deve ser uma imagem PNG ou JPG.");

        return new DocumentLogoModel
        {
            Sha256 = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant(),
            ContentType = contentType,
            Data = data,
            CreatedAt = DateTime.UtcNow
        };
    }

    public string DataUrl => $"data:{ContentType};base64,{Convert.ToBase64String(Data)}";
}
