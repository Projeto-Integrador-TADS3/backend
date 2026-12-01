namespace Models;

using System.Text.Json;

// Documento imprimível da proposta ("Gerar proposta"): modelo de texto congelado e ajustes do comercial.
public partial class ProposalModel
{
    private static readonly JsonSerializerOptions DocumentJson = new(JsonSerializerDefaults.Web);

    /// <summary>Modelo do documento (empresa, logo, textos e responsáveis) no momento em que foi congelado.</summary>
    public string? DocumentSnapshotJson { get; private set; }

    public DateTime? DocumentFrozenAt { get; private set; }

    /// <summary>Ajustes do comercial sobre o modelo congelado (cláusulas desligadas, editadas ou novas).</summary>
    public string? DocumentOverrideJson { get; private set; }

    /// <summary>Quando o link foi enviado ao cliente pela primeira vez nesta revisão. Depois disso o texto do documento só muda com uma revisão nova.</summary>
    public DateTime? SharedAt { get; private set; }

    public bool HasFrozenDocument => !string.IsNullOrEmpty(DocumentSnapshotJson);

    public DocumentOverride? DocumentOverride => string.IsNullOrEmpty(DocumentOverrideJson)
        ? null
        : JsonSerializer.Deserialize<DocumentOverride>(DocumentOverrideJson, DocumentJson);

    public void FreezeDocument(string snapshotJson)
    {
        if (string.IsNullOrWhiteSpace(snapshotJson))
        {
            throw new ArgumentException("Modelo do documento inválido.");
        }

        DocumentSnapshotJson = snapshotJson;
        // O MySQL guarda microssegundos; truncar aqui evita a data mudar de precisão ao recarregar.
        var now = DateTime.UtcNow;
        DocumentFrozenAt = new DateTime(now.Ticks - now.Ticks % 10, DateTimeKind.Utc);
    }

    public void MarkShared() => SharedAt ??= DateTime.UtcNow;

    public void SetDocumentOverride(DocumentOverride? value)
    {
        DocumentOverrideJson = value == null ? null : JsonSerializer.Serialize(value, DocumentJson);
    }

    /// <summary>
    /// Ajuste do documento definido na criação ou revisão da proposta (nulo = sem ajuste). Congela o modelo junto
    /// quando a proposta ainda não tem um, como o ajuste feito depois pela tela do documento.
    /// </summary>
    public void ApplyDocumentOverride(DocumentOverride? value, string? snapshotJson)
    {
        if (snapshotJson != null && !HasFrozenDocument)
        {
            FreezeDocument(snapshotJson);
        }

        SetDocumentOverride(value);
    }

    /// <summary>
    /// A revisão herda o documento da anterior (modelo congelado e ajustes), como herda os demais dados.
    /// O congelado guarda só os textos do idioma da proposta; se a revisão troca de idioma, começa do modelo atual.
    /// </summary>
    public void InheritDocumentFrom(ProposalModel previous)
    {
        ArgumentNullException.ThrowIfNull(previous);
        if (Language != previous.Language)
        {
            return;
        }

        DocumentSnapshotJson = previous.DocumentSnapshotJson;
        DocumentFrozenAt = previous.DocumentFrozenAt;
        DocumentOverrideJson = previous.DocumentOverrideJson;
    }
}
