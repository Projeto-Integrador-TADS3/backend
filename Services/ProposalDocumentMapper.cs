namespace Services;

using DTOs;
using Models;
using Models.Enums;

/// <summary>Conversões entre o modelo do documento (entidade e registros) e os DTOs da API.</summary>
public static class ProposalDocumentMapper
{
    public static ProposalDocumentSettingsData ToData(SaveProposalDocumentSettingsRequest req) => new(
        req.LegalName, req.TradeName, req.Cnpj, req.StateRegistration, req.Address, req.Phone,
        req.Email, req.Website, req.Accreditation, req.ValidityDays,
        new DocumentTexts(ToTextSet(req.Texts?.Pt), ToTextSet(req.Texts?.En)),
        (req.Signatories ?? new List<DocumentSignatoryDto>())
            .Select(s => new DocumentSignatory(s.Name, s.Title, s.Registration))
            .ToList(),
        req.SealImageOnly);

    public static DocumentTextSet ToTextSet(DocumentTextSetDto? dto) => new(
        dto?.Intro ?? string.Empty,
        dto?.AnatelNotice ?? string.Empty,
        dto?.Closing ?? string.Empty,
        (dto?.Clauses ?? new List<DocumentClauseDto>())
            .Select(c => new DocumentClause(c.Id, c.Title, c.Text, c.IsRequired, c.IsEnabledByDefault))
            .ToList());

    public static DocumentTextSetDto ToTextSetDto(DocumentTextSet set) => new()
    {
        Intro = set.Intro,
        AnatelNotice = set.AnatelNotice,
        Closing = set.Closing,
        Clauses = (set.Clauses ?? Array.Empty<DocumentClause>()).Select(ToClauseDto).ToList()
    };

    public static DocumentClauseDto ToClauseDto(DocumentClause c) => new()
    {
        Id = c.Id,
        Title = c.Title,
        Text = c.Text,
        IsRequired = c.IsRequired,
        IsEnabledByDefault = c.IsEnabledByDefault
    };

    public static DocumentTextsDto ToTextsDto(DocumentTexts texts) => new()
    {
        Pt = ToTextSetDto(texts.Pt),
        En = ToTextSetDto(texts.En)
    };

    public static List<DocumentSignatoryDto> ToSignatoryDtos(IEnumerable<DocumentSignatory> signatories) =>
        signatories.Select(s => new DocumentSignatoryDto { Name = s.Name, Title = s.Title, Registration = s.Registration }).ToList();

    public static ProposalDocumentSettingsDto ToSettingsDto(ProposalDocumentSettingsModel? e, string logoDataUrl, string sealDataUrl, string inmetroSealDataUrl) => new()
    {
        LegalName = e?.LegalName ?? string.Empty,
        TradeName = e?.TradeName ?? string.Empty,
        Cnpj = e?.Cnpj ?? string.Empty,
        StateRegistration = e?.StateRegistration ?? string.Empty,
        Address = e?.Address ?? string.Empty,
        Phone = e?.Phone ?? string.Empty,
        Email = e?.Email ?? string.Empty,
        Website = e?.Website ?? string.Empty,
        Accreditation = e?.Accreditation ?? string.Empty,
        ValidityDays = e?.ValidityDays ?? ProposalDocumentDefaults.ValidityDays,
        Texts = ToTextsDto(e?.Texts ?? ProposalDocumentDefaults.Texts),
        Signatories = ToSignatoryDtos(e?.Signatories ?? Array.Empty<DocumentSignatory>()),
        LogoDataUrl = logoDataUrl,
        SealDataUrl = sealDataUrl,
        InmetroSealDataUrl = inmetroSealDataUrl,
        SealImageOnly = e?.SealImageOnly ?? false,
        IsConfigured = e?.IsConfigured ?? false,
        IsSaved = e != null,
        Version = e?.Version ?? 0,
        UpdatedAt = e?.UpdatedAt ?? e?.CreatedAt,
        UpdatedByName = e?.UpdatedByName ?? string.Empty,
        AllowedTokens = DocumentContentRules.AllowedTokens.ToList(),
        DefaultTexts = ToTextsDto(ProposalDocumentDefaults.Texts),
        DefaultValidityDays = ProposalDocumentDefaults.ValidityDays
    };

    /// <summary>Modelo no idioma da proposta. Sem modelo salvo, vale o padrão do sistema com os dados da empresa em branco.</summary>
    public static ProposalDocumentTemplateDto ToTemplate(ProposalDocumentSettingsModel? e, ProposalLanguage language, string logoDataUrl, string sealDataUrl, string inmetroSealDataUrl)
    {
        var texts = e?.Texts ?? ProposalDocumentDefaults.Texts;
        return new ProposalDocumentTemplateDto
        {
            LegalName = e?.LegalName ?? string.Empty,
            TradeName = e?.TradeName ?? string.Empty,
            Cnpj = e?.Cnpj ?? string.Empty,
            StateRegistration = e?.StateRegistration ?? string.Empty,
            Address = e?.Address ?? string.Empty,
            Phone = e?.Phone ?? string.Empty,
            Email = e?.Email ?? string.Empty,
            Website = e?.Website ?? string.Empty,
            Accreditation = e?.Accreditation ?? string.Empty,
            LogoSha256 = e?.LogoSha256 ?? string.Empty,
            LogoDataUrl = logoDataUrl,
            SealSha256 = e?.SealSha256 ?? string.Empty,
            SealDataUrl = sealDataUrl,
            InmetroSealSha256 = e?.InmetroSealSha256 ?? string.Empty,
            InmetroSealDataUrl = inmetroSealDataUrl,
            SealImageOnly = e?.SealImageOnly ?? false,
            ValidityDays = e?.ValidityDays ?? ProposalDocumentDefaults.ValidityDays,
            Texts = ToTextSetDto(language == ProposalLanguage.Ingles ? texts.En : texts.Pt),
            Signatories = ToSignatoryDtos(e?.Signatories ?? Array.Empty<DocumentSignatory>())
        };
    }

    /// <summary>Modelo atual sem imagens, com os textos dos dois idiomas. Sem modelo salvo, valem os padrões do sistema.</summary>
    public static ProposalDocumentModelDto ToModelDto(ProposalDocumentSettingsModel? e) => new()
    {
        LegalName = e?.LegalName ?? string.Empty,
        TradeName = e?.TradeName ?? string.Empty,
        Cnpj = e?.Cnpj ?? string.Empty,
        StateRegistration = e?.StateRegistration ?? string.Empty,
        Address = e?.Address ?? string.Empty,
        Phone = e?.Phone ?? string.Empty,
        Email = e?.Email ?? string.Empty,
        Website = e?.Website ?? string.Empty,
        Accreditation = e?.Accreditation ?? string.Empty,
        ValidityDays = e?.ValidityDays ?? ProposalDocumentDefaults.ValidityDays,
        Texts = ToTextsDto(e?.Texts ?? ProposalDocumentDefaults.Texts),
        Signatories = ToSignatoryDtos(e?.Signatories ?? Array.Empty<DocumentSignatory>()),
        IsConfigured = e?.IsConfigured ?? false,
        AllowedTokens = DocumentContentRules.AllowedTokens.ToList()
    };

    public static ProposalDocumentOverrideDto? ToOverrideDto(DocumentOverride? value) => value == null
        ? null
        : new ProposalDocumentOverrideDto
        {
            Intro = value.Intro,
            AnatelNotice = value.AnatelNotice,
            Closing = value.Closing,
            Clauses = value.Clauses?.Select(c => new DocumentOverrideClauseDto
            {
                Id = c.Id,
                Title = c.Title,
                Text = c.Text,
                Enabled = c.Enabled,
                IsCustom = c.IsCustom
            }).ToList(),
            UpdatedAt = value.UpdatedAt,
            UpdatedByName = value.UpdatedByName
        };
}
