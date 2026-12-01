namespace DTOs;

using System.Text.Json.Nodes;

public class DocumentSignatoryDto
{
    public string Name { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Registration { get; set; } = string.Empty;
}

public class DocumentClauseDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    /// <summary>Obrigatória: o comercial não consegue desligar nem alterar nas propostas.</summary>
    public bool IsRequired { get; set; }
    public bool IsEnabledByDefault { get; set; } = true;
}

public class DocumentTextSetDto
{
    public string Intro { get; set; } = string.Empty;
    public string AnatelNotice { get; set; } = string.Empty;
    public string Closing { get; set; } = string.Empty;
    public List<DocumentClauseDto> Clauses { get; set; } = new();
}

public class DocumentTextsDto
{
    public DocumentTextSetDto Pt { get; set; } = new();
    public DocumentTextSetDto En { get; set; } = new();
}

/// <summary>Dados da empresa emissora que aparecem no cabeçalho do documento. Um só lugar para modelo, requisição e documento.</summary>
public abstract class DocumentCompanyDto
{
    public string LegalName { get; set; } = string.Empty;
    public string TradeName { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public string StateRegistration { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Website { get; set; } = string.Empty;
    public string Accreditation { get; set; } = string.Empty;
    public int ValidityDays { get; set; }
}

/// <summary>Empresa emissora, logo, selos Anatel e Inmetro, textos-base e responsáveis técnicos. Editado pelo Admin.</summary>
public class ProposalDocumentSettingsDto : DocumentCompanyDto
{
    public DocumentTextsDto Texts { get; set; } = new();
    public List<DocumentSignatoryDto> Signatories { get; set; } = new();
    /// <summary>Imagem da logo em data URL (PNG ou JPG), ou vazio.</summary>
    public string LogoDataUrl { get; set; } = string.Empty;
    /// <summary>Imagem do selo Anatel em data URL (PNG ou JPG), ou vazio.</summary>
    public string SealDataUrl { get; set; } = string.Empty;
    /// <summary>Imagem do selo Inmetro em data URL (PNG ou JPG), ou vazio.</summary>
    public string InmetroSealDataUrl { get; set; } = string.Empty;
    /// <summary>Mostra só a imagem dos selos (sem o texto do selo nem o aviso da homologação Anatel). Vale para o selo Anatel e o Inmetro; só vale com ao menos uma imagem de selo.</summary>
    public bool SealImageOnly { get; set; }
    public bool IsConfigured { get; set; }
    /// <summary>False enquanto o Admin nunca salvou: os textos são os padrões do sistema.</summary>
    public bool IsSaved { get; set; }
    /// <summary>Versão atual do modelo. Volta no salvamento para detectar edição simultânea.</summary>
    public int Version { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string UpdatedByName { get; set; } = string.Empty;
    public List<string> AllowedTokens { get; set; } = new();
    /// <summary>Textos e validade padrão do sistema, para "Restaurar padrão".</summary>
    public DocumentTextsDto DefaultTexts { get; set; } = new();
    public int DefaultValidityDays { get; set; }
}

public class SaveProposalDocumentSettingsRequest : DocumentCompanyDto
{
    public DocumentTextsDto? Texts { get; set; }
    public List<DocumentSignatoryDto>? Signatories { get; set; }
    /// <summary>Mostra só a imagem dos selos (vale para os dois). Sem nenhuma imagem de selo enviada, a API recusa (400).</summary>
    public bool SealImageOnly { get; set; }
    /// <summary>Versão que a tela carregou. Diferente da atual: outra pessoa salvou antes (409).</summary>
    public int? Version { get; set; }
}

public class RestoreProposalDocumentSettingsRequest
{
    public int Version { get; set; }
    public int? CurrentVersion { get; set; }
}

public class ProposalDocumentVersionDto
{
    public int Version { get; set; }
    public string ChangedByUserName { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public JsonNode? Snapshot { get; set; }
}

/// <summary>Modelo do documento no idioma da proposta. É o que fica congelado na proposta.</summary>
public class ProposalDocumentTemplateDto : DocumentCompanyDto
{
    /// <summary>Hash da logo (o que fica congelado na proposta). A imagem em si vem em <see cref="LogoDataUrl"/> na resposta.</summary>
    public string LogoSha256 { get; set; } = string.Empty;
    /// <summary>Imagem da logo em data URL, preenchida na resposta a partir do hash. Não é gravada no documento congelado.</summary>
    public string LogoDataUrl { get; set; } = string.Empty;
    /// <summary>Hash da imagem do selo Anatel (o que fica congelado na proposta). Congelados antigos não têm este campo: vazio.</summary>
    public string SealSha256 { get; set; } = string.Empty;
    /// <summary>Imagem do selo em data URL, preenchida na resposta a partir do hash, só quando a proposta inclui o Selo Anatel. Não é gravada no documento congelado.</summary>
    public string SealDataUrl { get; set; } = string.Empty;
    /// <summary>Hash da imagem do selo Inmetro (o que fica congelado na proposta). Congelados antigos não têm este campo: vazio.</summary>
    public string InmetroSealSha256 { get; set; } = string.Empty;
    /// <summary>Imagem do selo Inmetro em data URL, preenchida na resposta a partir do hash, só quando a proposta inclui o Selo Inmetro. Não é gravada no documento congelado.</summary>
    public string InmetroSealDataUrl { get; set; } = string.Empty;
    /// <summary>Mostra só a imagem dos selos, sem o texto do selo nem o aviso da homologação Anatel (vale para os dois selos).</summary>
    public bool SealImageOnly { get; set; }
    public DocumentTextSetDto Texts { get; set; } = new();
    public List<DocumentSignatoryDto> Signatories { get; set; } = new();
}

/// <summary>
/// Modelo atual do documento para o comercial ajustar textos e cláusulas ao criar ou revisar uma proposta: empresa,
/// textos nos dois idiomas e responsáveis. Sem imagens (logo e selos).
/// </summary>
public class ProposalDocumentModelDto : DocumentCompanyDto
{
    public DocumentTextsDto Texts { get; set; } = new();
    public List<DocumentSignatoryDto> Signatories { get; set; } = new();
    /// <summary>False enquanto faltam razão social e CNPJ: o Admin ainda não configurou, e valem os textos padrão do sistema.</summary>
    public bool IsConfigured { get; set; }
    public List<string> AllowedTokens { get; set; } = new();
}

public class DocumentOverrideClauseDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    /// <summary>Criada só para esta proposta (não existe no modelo).</summary>
    public bool IsCustom { get; set; }
}

/// <summary>Ajustes do comercial numa proposta. Campo nulo = vale o texto do modelo.</summary>
public class ProposalDocumentOverrideDto
{
    public string? Intro { get; set; }
    public string? AnatelNotice { get; set; }
    public string? Closing { get; set; }
    public List<DocumentOverrideClauseDto>? Clauses { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string UpdatedByName { get; set; } = string.Empty;
}

public class SaveProposalDocumentOverrideRequest
{
    public string? Intro { get; set; }
    public string? AnatelNotice { get; set; }
    public string? Closing { get; set; }
    public List<DocumentOverrideClauseDto>? Clauses { get; set; }
}

public class ProposalDocumentDto
{
    public Guid ProposalId { get; set; }
    public PublicProposalDto Proposal { get; set; } = new();
    public ProposalDocumentTemplateDto Template { get; set; } = new();
    /// <summary>Ajustes do comercial nesta proposta, ou nulo quando vale o modelo.</summary>
    public ProposalDocumentOverrideDto? Override { get; set; }
    /// <summary>False: prévia com os textos atuais. True: textos congelados na proposta.</summary>
    public bool IsFrozen { get; set; }
    public DateTime? FrozenAt { get; set; }
    /// <summary>False quando faltam razão social ou CNPJ da empresa emissora.</summary>
    public bool IsConfigured { get; set; }
    public DateOnly ValidUntil { get; set; }
    public int GeneratedCount { get; set; }
    public DateTime? LastGeneratedAt { get; set; }
    public string LastGeneratedBy { get; set; } = string.Empty;
    /// <summary>Os textos e as cláusulas podem ser ajustados ou trocados pelos atuais: só revisão atual, ainda emitida e sem link enviado ao cliente.</summary>
    public bool CanRefresh { get; set; }
    /// <summary>O link desta revisão já foi enviado ao cliente: o texto só muda com uma revisão nova.</summary>
    public bool IsShared { get; set; }
    /// <summary>Campos que os textos podem usar entre chaves, por exemplo {cliente}.</summary>
    public List<string> AllowedTokens { get; set; } = new();
    /// <summary>Os textos atuais do Admin diferem dos congelados na proposta.</summary>
    public bool TemplateChangedSinceFrozen { get; set; }
}

public class GenerateProposalDocumentRequest
{
    public bool Refresh { get; set; }
}
