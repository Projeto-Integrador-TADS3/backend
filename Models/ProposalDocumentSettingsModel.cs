namespace Models;

using System.Text.Json;

public sealed record ProposalDocumentSettingsData(
    string LegalName,
    string TradeName,
    string Cnpj,
    string StateRegistration,
    string Address,
    string Phone,
    string Email,
    string Website,
    string Accreditation,
    int ValidityDays,
    DocumentTexts Texts,
    IReadOnlyList<DocumentSignatory> Signatories,
    bool SealImageOnly = false);

/// <summary>
/// Perfil da empresa emissora e textos-base do documento da proposta. Existe uma única linha;
/// sem ela, a API devolve o padrão (<see cref="ProposalDocumentDefaults"/>). Cada gravação cria uma versão.
/// </summary>
public class ProposalDocumentSettingsModel : BaseModel, IVersionedEntity
{
    public const int MaxSignatories = 6;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string LegalName { get; private set; } = string.Empty;
    public string TradeName { get; private set; } = string.Empty;
    public string Cnpj { get; private set; } = string.Empty;
    public string StateRegistration { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Website { get; private set; } = string.Empty;
    public string Accreditation { get; private set; } = string.Empty;
    public int ValidityDays { get; private set; } = ProposalDocumentDefaults.ValidityDays;
    public string TextsJson { get; private set; } = "{}";
    public string SignatoriesJson { get; private set; } = "[]";
    public string UpdatedByName { get; private set; } = string.Empty;
    public int Version { get; private set; } = 1;

    /// <summary>Hash da logo atual em <see cref="DocumentLogoModel"/>; vazio quando não há logo.</summary>
    public string LogoSha256 { get; private set; } = string.Empty;

    /// <summary>Hash da imagem do selo Anatel (o selo "original", nome mantido por compatibilidade) em <see cref="DocumentLogoModel"/>; vazio quando não há imagem.</summary>
    public string SealSha256 { get; private set; } = string.Empty;

    /// <summary>Hash da imagem do selo Inmetro em <see cref="DocumentLogoModel"/>; vazio quando não há imagem.</summary>
    public string InmetroSealSha256 { get; private set; } = string.Empty;

    /// <summary>
    /// Mostra só a imagem dos selos (Anatel e Inmetro), sem o texto do selo nem o aviso da homologação Anatel.
    /// Vale para os dois selos (o nome é mantido por compatibilidade) e exige ao menos uma imagem de selo.
    /// </summary>
    public bool SealImageOnly { get; private set; }

    public ProposalDocumentSettingsModel(ProposalDocumentSettingsData data, string? updatedBy)
    {
        Update(data, updatedBy);
    }

    private ProposalDocumentSettingsModel()
    {
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(LegalName) && !string.IsNullOrWhiteSpace(Cnpj);

    public bool HasLogo => LogoSha256.Length > 0;

    public bool HasSeal => SealSha256.Length > 0;

    public bool HasInmetroSeal => InmetroSealSha256.Length > 0;

    /// <summary>Há imagem de algum dos selos: condição para "mostrar só a imagem".</summary>
    public bool HasAnySealImage => HasSeal || HasInmetroSeal;

    public DocumentTexts Texts => ReadTexts(TextsJson);

    public IReadOnlyList<DocumentSignatory> Signatories =>
        JsonSerializer.Deserialize<List<DocumentSignatory>>(SignatoriesJson, Json) ?? new List<DocumentSignatory>();

    /// <summary>Lê os textos gravados. Conjunto ausente cai no padrão; texto esvaziado de propósito continua vazio.</summary>
    public static DocumentTexts ReadTexts(string? json)
    {
        var parsed = string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<DocumentTexts>(json, Json);
        return new DocumentTexts(
            Merge(parsed?.Pt, ProposalDocumentDefaults.Texts.Pt),
            Merge(parsed?.En, ProposalDocumentDefaults.Texts.En));
    }

    /// <summary>Mesma regra de <see cref="ReadTexts"/>, para um conjunto já lido (por exemplo, de uma versão antiga do histórico).</summary>
    public static DocumentTextSet Merge(DocumentTextSet? saved, DocumentTextSet fallback) => new(
        saved?.Intro ?? fallback.Intro,
        saved?.AnatelNotice ?? fallback.AnatelNotice,
        saved?.Closing ?? fallback.Closing,
        saved?.Clauses ?? fallback.Clauses ?? Array.Empty<DocumentClause>());

    public void Update(ProposalDocumentSettingsData data, string? updatedBy)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.ValidityDays is < 1 or > 365)
        {
            throw new ArgumentException("A validade da proposta deve ficar entre 1 e 365 dias.");
        }

        var email = TextRules.Limit(data.Email, 180, "E-mail").ToLowerInvariant();
        if (email.Length > 0 && (!email.Contains('@') || email.Contains(' ')))
        {
            throw new ArgumentException("E-mail da empresa inválido.");
        }

        var signatories = (data.Signatories ?? Array.Empty<DocumentSignatory>())
            .Select(s => new DocumentSignatory(
                TextRules.Limit(s.Name, 120, "Nome do responsável"),
                TextRules.Limit(s.Title, 120, "Cargo do responsável"),
                TextRules.Limit(s.Registration, 60, "Registro do responsável")))
            .ToList();

        if (signatories.Count > MaxSignatories)
        {
            throw new ArgumentException($"Cadastre no máximo {MaxSignatories} responsáveis técnicos.");
        }

        if (signatories.Any(s => s.Name.Length == 0))
        {
            throw new ArgumentException("Informe o nome de cada responsável técnico ou remova a linha vazia.");
        }

        if (data.SealImageOnly && !HasAnySealImage)
        {
            throw new ArgumentException("Envie a imagem do selo Anatel ou do selo Inmetro antes de mostrar só a imagem.");
        }

        var texts = new DocumentTexts(
            CleanSet(data.Texts.Pt, "em português"),
            CleanSet(data.Texts.En, "em inglês"));

        LegalName = TextRules.Limit(data.LegalName, 160, "Razão social");
        TradeName = TextRules.Limit(data.TradeName, 120, "Nome fantasia");
        Cnpj = TextRules.Limit(data.Cnpj, 18, "CNPJ");
        StateRegistration = TextRules.Limit(data.StateRegistration, 30, "Inscrição estadual");
        Address = TextRules.Limit(data.Address, 255, "Endereço");
        Phone = TextRules.Limit(data.Phone, 30, "Telefone");
        Email = email;
        Website = TextRules.Limit(data.Website, 200, "Site");
        Accreditation = TextRules.Limit(data.Accreditation, 300, "Acreditação");
        ValidityDays = data.ValidityDays;
        SealImageOnly = data.SealImageOnly;
        TextsJson = JsonSerializer.Serialize(texts, Json);
        SignatoriesJson = JsonSerializer.Serialize(signatories, Json);
        UpdatedByName = TextRules.Limit(updatedBy, 120, "Autor");
        Touch();
    }

    /// <summary>Aponta o modelo para uma logo já validada e guardada em <see cref="DocumentLogoModel"/>.</summary>
    public void SetLogo(string logoSha256, string? updatedBy)
    {
        LogoSha256 = TextRules.Clean(logoSha256);
        UpdatedByName = TextRules.Limit(updatedBy, 120, "Autor");
        Touch();
    }

    public void RemoveLogo(string? updatedBy) => SetLogo(string.Empty, updatedBy);

    /// <summary>Aponta o modelo para a imagem do selo Anatel, já validada e guardada em <see cref="DocumentLogoModel"/>.</summary>
    public void SetSeal(string sealSha256, string? updatedBy)
    {
        SealSha256 = TextRules.Clean(sealSha256);
        UpdatedByName = TextRules.Limit(updatedBy, 120, "Autor");
        Touch();
    }

    /// <summary>Sem nenhuma imagem de selo não há "só a imagem": a opção volta a desligada (ela continua se o selo Inmetro tem imagem).</summary>
    public void RemoveSeal(string? updatedBy)
    {
        SetSeal(string.Empty, updatedBy);
        SealImageOnly &= HasAnySealImage;
    }

    /// <summary>Aponta o modelo para a imagem do selo Inmetro, já validada e guardada em <see cref="DocumentLogoModel"/>.</summary>
    public void SetInmetroSeal(string inmetroSealSha256, string? updatedBy)
    {
        InmetroSealSha256 = TextRules.Clean(inmetroSealSha256);
        UpdatedByName = TextRules.Limit(updatedBy, 120, "Autor");
        Touch();
    }

    /// <summary>Remove a imagem do selo Inmetro; sem nenhuma imagem de selo, "só a imagem" volta a desligada.</summary>
    public void RemoveInmetroSeal(string? updatedBy)
    {
        SetInmetroSeal(string.Empty, updatedBy);
        SealImageOnly &= HasAnySealImage;
    }

    public void IncrementVersion() => Version++;

    /// <summary>A logo e os selos entram só pelo hash (mais a opção do selo): guardar a imagem em cada versão incharia o histórico.</summary>
    public object BuildVersionSnapshot() => new
    {
        Id,
        Version,
        LegalName,
        TradeName,
        Cnpj,
        StateRegistration,
        Address,
        Phone,
        Email,
        Website,
        Accreditation,
        ValidityDays,
        Texts,
        Signatories,
        LogoSha256,
        SealSha256,
        InmetroSealSha256,
        SealImageOnly
    };

    private static DocumentTextSet CleanSet(DocumentTextSet set, string language)
    {
        ArgumentNullException.ThrowIfNull(set);

        var clauses = (set.Clauses ?? Array.Empty<DocumentClause>()).ToList();
        if (clauses.Count > DocumentContentRules.MaxClauses)
        {
            throw new ArgumentException($"Condições gerais {language}: no máximo {DocumentContentRules.MaxClauses} cláusulas.");
        }

        var field = $"Condições gerais {language}";
        var cleaned = clauses.Select(clause =>
        {
            var required = clause.IsRequired;
            return new DocumentClause(
                DocumentContentRules.CleanClauseId(clause.Id, field),
                DocumentContentRules.CleanClauseTitle(clause.Title, field),
                DocumentContentRules.CleanClauseText(clause.Text, field),
                required,
                required || clause.IsEnabledByDefault);
        }).ToList();
        DocumentContentRules.EnsureUniqueIds(cleaned.Select(c => c.Id), field);

        return new DocumentTextSet(
            DocumentContentRules.CleanText(set.Intro, DocumentContentRules.MaxTextLength, $"Abertura {language}"),
            DocumentContentRules.CleanText(set.AnatelNotice, DocumentContentRules.MaxTextLength, $"Aviso da homologação Anatel {language}"),
            DocumentContentRules.CleanText(set.Closing, DocumentContentRules.MaxTextLength, $"Fechamento {language}"),
            cleaned);
    }
}
