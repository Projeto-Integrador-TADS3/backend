namespace Services;

using System.Security.Claims;
using System.Text.Json;
using Data;
using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;
using Utils;

/// <summary>
/// Documento da proposta. O modelo (empresa, logo, selo, textos, cláusulas, responsáveis) é congelado na proposta na
/// primeira geração ou ao criar o link do cliente, para que mudar o modelo depois não altere o que já foi enviado.
/// O comercial pode ajustar cláusulas e textos de uma proposta sem mexer no modelo, enquanto o link não foi enviado.
/// </summary>
/// <summary>Resultado de <see cref="ProposalDocumentService.PlanOverrideAsync"/>: o ajuste (nulo = sem ajuste) e o modelo a congelar junto.</summary>
public sealed record DocumentOverridePlan(DocumentOverride? Override, string? SnapshotToFreeze);

public class ProposalDocumentService
{
    /// <summary>Evita registrar um evento a cada clique de "Baixar PDF" do cliente.</summary>
    private static readonly TimeSpan DownloadEventWindow = TimeSpan.FromMinutes(10);

    private static readonly JsonSerializerOptions Json = AppDbContext.SnapshotJsonOptions;

    private readonly AppDbContext _context;
    private readonly ProposalEditLocks _locks;
    private readonly ProposalDocumentSettingsService _settings;

    public ProposalDocumentService(AppDbContext context, ProposalEditLocks locks, ProposalDocumentSettingsService settings)
    {
        _context = context;
        _locks = locks;
        _settings = settings;
    }

    /// <summary>Proposta com tudo que o documento precisa.</summary>
    public async Task<ProposalModel> LoadProposalAsync(Guid id, bool tracking)
    {
        IQueryable<ProposalModel> query = _context.Proposals
            .Include(p => p.User)
            .Include(p => p.Events)
            .Include(p => p.Items).ThenInclude(i => i.Services)
            .AsSplitQuery();

        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException("Proposta não encontrada");
    }

    public async Task<ProposalDocumentDto> BuildAsync(ProposalModel proposal, DateTime linkExpiresAt)
    {
        var settings = await _settings.FindAsync();
        var frozen = TryReadFrozen(proposal);
        var current = ProposalDocumentMapper.ToTemplate(settings, proposal.Language, string.Empty, string.Empty, string.Empty);

        var generated = proposal.Events
            .Where(e => e.Type == ProposalEventType.DocumentGenerated)
            .OrderBy(e => e.CreatedAt)
            .ToList();
        var last = generated.LastOrDefault();

        var template = frozen ?? current;
        // As imagens não são gravadas no documento congelado, só o hash; aqui elas voltam para a resposta.
        if (template.LogoSha256.Length > 0)
        {
            template.LogoDataUrl = await _settings.LogoDataUrlAsync(template.LogoSha256);
        }

        // O selo só aparece (e só é enviado) quando a proposta inclui o Selo Anatel.
        if (template.SealSha256.Length > 0 && proposal.Deliverables.Contains(DeliverableType.SeloAnatel))
        {
            template.SealDataUrl = await _settings.LogoDataUrlAsync(template.SealSha256);
        }

        // Idem para o selo Inmetro: só com o entregável 5 na proposta.
        if (template.InmetroSealSha256.Length > 0 && proposal.Deliverables.Contains(DeliverableType.SeloInmetro))
        {
            template.InmetroSealDataUrl = await _settings.LogoDataUrlAsync(template.InmetroSealSha256);
        }

        var validUntil = DateOnly.FromDateTime(BrazilTime.ToLocal(proposal.CreatedAt).Date).AddDays(template.ValidityDays);

        return new ProposalDocumentDto
        {
            ProposalId = proposal.Id,
            Proposal = ProposalMapper.ToPublicDto(proposal, linkExpiresAt),
            Template = template,
            Override = ProposalDocumentMapper.ToOverrideDto(proposal.DocumentOverride),
            IsFrozen = frozen != null,
            FrozenAt = frozen != null ? proposal.DocumentFrozenAt : null,
            IsConfigured = frozen != null || settings?.IsConfigured == true,
            ValidUntil = validUntil,
            GeneratedCount = generated.Count,
            LastGeneratedAt = last?.CreatedAt,
            LastGeneratedBy = last?.UserName ?? string.Empty,
            CanRefresh = CanEditContent(proposal),
            IsShared = proposal.SharedAt != null,
            AllowedTokens = DocumentContentRules.AllowedTokens.ToList(),
            TemplateChangedSinceFrozen = frozen != null && settings?.IsConfigured == true && Fingerprint(frozen) != Fingerprint(current)
        };
    }

    /// <summary>Modelo atual da empresa (sem imagens) para ajustar os textos ao criar ou revisar uma proposta.</summary>
    public async Task<ProposalDocumentModelDto> GetModelAsync() =>
        ProposalDocumentMapper.ToModelDto(await _settings.FindAsync());

    /// <summary>O cliente só enxerga o necessário para o documento: sem contagem nem autor das gerações internas.</summary>
    public static ProposalDocumentDto ToClientView(ProposalDocumentDto document)
    {
        document.GeneratedCount = 0;
        document.LastGeneratedAt = null;
        document.LastGeneratedBy = string.Empty;
        document.CanRefresh = false;
        document.IsShared = false;
        document.TemplateChangedSinceFrozen = false;
        if (document.Override != null)
        {
            document.Override.UpdatedAt = null;
            document.Override.UpdatedByName = string.Empty;
        }

        return document;
    }

    /// <summary>
    /// Gera o documento: congela o modelo atual na proposta (se ainda não estava ou se pediram atualização)
    /// e registra o evento na linha do tempo. Atualizar também descarta os ajustes do comercial.
    /// </summary>
    public async Task<ProposalDocumentDto> GenerateAsync(Guid id, bool refresh, ClaimsPrincipal user)
    {
        var proposal = await LoadProposalAsync(id, tracking: true);
        var alreadyFrozen = TryReadFrozen(proposal) != null;

        if (refresh)
        {
            // Trocar os textos descarta ajustes de quem estiver editando; por isso exige a edição aberta, como o ajuste.
            EnsureEditable(proposal);
            await _locks.EnsureHeldByAsync(proposal.Code, user.GetUserId());
        }

        if (!alreadyFrozen || refresh)
        {
            await FreezeAsync(proposal, requireConfigured: true);
        }

        if (refresh)
        {
            proposal.SetDocumentOverride(null);
        }

        proposal.AddEvent(
            ProposalEventType.DocumentGenerated,
            null,
            refresh && alreadyFrozen ? "refreshed" : null,
            user.GetUserId(),
            user.GetUserName());

        await _context.SaveChangesAsync();
        return await BuildAsync(proposal, DateTime.UtcNow);
    }

    /// <summary>
    /// Ao criar o link do cliente: congela o modelo (se a empresa está configurada) e marca a revisão como enviada,
    /// o que trava o texto do documento até existir uma revisão nova.
    /// </summary>
    public async Task PrepareShareAsync(Guid id)
    {
        var proposal = await LoadProposalAsync(id, tracking: true);
        if (TryReadFrozen(proposal) == null)
        {
            await FreezeAsync(proposal, requireConfigured: false);
        }

        proposal.MarkShared();
        await _context.SaveChangesAsync();
    }

    /// <summary>Registra que o cliente baixou o PDF, no máximo uma vez a cada 10 minutos.</summary>
    public async Task RegisterClientDownloadAsync(Guid id, string who)
    {
        var proposal = await LoadProposalAsync(id, tracking: true);
        var recent = proposal.Events.Any(e =>
            e.Type == ProposalEventType.DocumentDownloaded && e.CreatedAt > DateTime.UtcNow - DownloadEventWindow);
        if (recent)
        {
            return;
        }

        proposal.AddEvent(ProposalEventType.DocumentDownloaded, null, null, null, $"Cliente ({who})");
        await _context.SaveChangesAsync();
    }

    // ---- Ajuste por proposta -----------------------------------------------------

    /// <summary>
    /// Grava os ajustes do comercial (textos e cláusulas desta proposta). Só quem está com a edição da proposta
    /// aberta (trava de edição) consegue gravar, então duas pessoas nunca editam ao mesmo tempo. Comercial e Admin
    /// podem desligar e alterar qualquer cláusula, inclusive as marcadas como obrigatórias no modelo (a marca só
    /// avisa na tela). Ajuste igual ao modelo é descartado.
    /// </summary>
    public async Task<ProposalDocumentDto> SaveOverrideAsync(Guid id, SaveProposalDocumentOverrideRequest req, ClaimsPrincipal user)
    {
        var proposal = await LoadProposalAsync(id, tracking: true);
        EnsureEditable(proposal);
        await _locks.EnsureHeldByAsync(proposal.Code, user.GetUserId());

        // Os ajustes se apoiam no modelo congelado, então congelar antes.
        var template = TryReadFrozen(proposal);
        if (template == null)
        {
            await FreezeAsync(proposal, requireConfigured: true);
            template = TryReadFrozen(proposal)!;
        }

        var next = BuildOverride(req, template, user.GetUserName());
        if (next == null && proposal.DocumentOverride == null)
        {
            // Nada a restaurar: não grava nem registra evento à toa.
            return await BuildAsync(proposal, DateTime.UtcNow);
        }

        proposal.SetDocumentOverride(next);
        proposal.AddEvent(ProposalEventType.DocumentEdited, null, next == null ? "reset" : "edited", user.GetUserId(), user.GetUserName());

        await _context.SaveChangesAsync();
        return await BuildAsync(proposal, DateTime.UtcNow);
    }

    public Task<ProposalDocumentDto> ResetOverrideAsync(Guid id, ClaimsPrincipal user) =>
        SaveOverrideAsync(id, new SaveProposalDocumentOverrideRequest(), user);

    /// <summary>
    /// Valida e monta o ajuste enviado junto com a criação ou a revisão da proposta, com as mesmas regras de
    /// <see cref="SaveOverrideAsync"/>. Vale contra o modelo congelado da revisão anterior (idioma igual) ou, sem ele,
    /// contra o modelo atual da empresa no idioma da nova proposta. Não grava nada: quem chama aplica o resultado na
    /// mesma transação da proposta, então um ajuste inválido (ArgumentException, 400) não cria nada.
    /// </summary>
    public async Task<DocumentOverridePlan> PlanOverrideAsync(
        SaveProposalDocumentOverrideRequest req,
        ProposalLanguage language,
        ProposalModel? previous,
        string userName)
    {
        var settings = await _settings.FindAsync();
        var frozen = previous != null && previous.Language == language ? TryReadFrozen(previous) : null;
        var template = frozen ?? ProposalDocumentMapper.ToTemplate(settings, language, string.Empty, string.Empty, string.Empty);

        var next = BuildOverride(req, template, userName);

        // Como no ajuste pela tela do documento, o ajuste se apoia num modelo congelado; sem modelo configurado fica só o ajuste.
        string? snapshot = next != null && frozen == null && settings?.IsConfigured == true
            ? JsonSerializer.Serialize(template, Json)
            : null;

        return new DocumentOverridePlan(next, snapshot);
    }

    private static DocumentOverride? BuildOverride(
        SaveProposalDocumentOverrideRequest req,
        ProposalDocumentTemplateDto template,
        string userName)
    {
        string? Text(string? value, string baseline, string field)
        {
            if (value == null)
            {
                return null;
            }

            var clean = DocumentContentRules.CleanText(value, DocumentContentRules.MaxTextLength, field);
            return clean == baseline.Trim() ? null : clean;
        }

        var intro = Text(req.Intro, template.Texts.Intro, "Abertura");
        var anatel = Text(req.AnatelNotice, template.Texts.AnatelNotice, "Aviso da homologação Anatel");
        var closing = Text(req.Closing, template.Texts.Closing, "Fechamento");
        var clauses = BuildClauseOverride(req.Clauses, template.Texts.Clauses);

        return intro == null && anatel == null && closing == null && clauses == null
            ? null
            : new DocumentOverride(intro, anatel, closing, clauses, DateTime.UtcNow, userName);
    }

    private static IReadOnlyList<DocumentOverrideClause>? BuildClauseOverride(
        List<DocumentOverrideClauseDto>? requested,
        List<DocumentClauseDto> baseline)
    {
        if (requested == null)
        {
            return null;
        }

        const string field = "Cláusulas desta proposta";
        if (requested.Count > DocumentContentRules.MaxClauses)
        {
            throw new ArgumentException($"{field}: no máximo {DocumentContentRules.MaxClauses} cláusulas.");
        }

        var baselineById = baseline.ToDictionary(c => c.Id, StringComparer.Ordinal);
        var result = new List<DocumentOverrideClause>();

        foreach (var clause in requested)
        {
            var id = DocumentContentRules.CleanClauseId(clause.Id, field);
            var title = DocumentContentRules.CleanClauseTitle(clause.Title, field);
            var text = DocumentContentRules.CleanClauseText(clause.Text, field);

            if (baselineById.TryGetValue(id, out var original))
            {
                result.Add(new DocumentOverrideClause(id, title, text, clause.Enabled, false));
            }
            else
            {
                result.Add(new DocumentOverrideClause(id, title, text, clause.Enabled, true));
            }
        }

        DocumentContentRules.EnsureUniqueIds(result.Select(c => c.Id), field);

        foreach (var original in baseline.Where(c => result.All(r => r.Id != c.Id)))
        {
            // Cláusula do modelo que não veio na lista fica desligada, para a lista nunca perder item sem aviso.
            result.Add(new DocumentOverrideClause(original.Id, original.Title, original.Text, false, false));
        }

        var identicalToModel = result.Count == baseline.Count
            && result.Zip(baseline).All(pair =>
                pair.First.Id == pair.Second.Id
                && !pair.First.IsCustom
                && pair.First.Enabled == pair.Second.IsEnabledByDefault
                && pair.First.Title == pair.Second.Title.Trim()
                && pair.First.Text == pair.Second.Text.Trim());

        return identicalToModel ? null : result;
    }

    // ---- Apoio -----------------------------------------------------------------

    private async Task<bool> FreezeAsync(ProposalModel proposal, bool requireConfigured)
    {
        var settings = await _settings.FindAsync();
        if (settings?.IsConfigured != true)
        {
            if (requireConfigured)
            {
                throw new DomainException("Antes de gerar a proposta, o Admin precisa informar a razão social e o CNPJ da empresa em Modelo da proposta.");
            }

            return false;
        }

        // Congela só o hash da logo e dos selos: a imagem fica uma vez em DocumentLogos, não em cada proposta.
        var template = ProposalDocumentMapper.ToTemplate(settings, proposal.Language, string.Empty, string.Empty, string.Empty);
        proposal.FreezeDocument(JsonSerializer.Serialize(template, Json));
        return true;
    }

    /// <summary>Texto do documento só muda na revisão atual, ainda emitida e com o link ainda não enviado ao cliente.</summary>
    private static bool CanEditContent(ProposalModel proposal) =>
        proposal.IsCurrentRevision && proposal.Status == ProposalStatus.Emitida && proposal.SharedAt == null;

    private static void EnsureEditable(ProposalModel proposal)
    {
        if (CanEditContent(proposal))
        {
            return;
        }

        throw new DomainException(proposal.IsCurrentRevision && proposal.Status == ProposalStatus.Emitida
            ? "O link desta proposta já foi enviado ao cliente, então o texto do documento não muda mais. Para alterar, crie uma revisão."
            : "Só é possível alterar os textos de uma proposta emitida, na revisão atual. Para mudar uma proposta já respondida ou substituída, crie uma revisão.");
    }

    /// <summary>Texto do modelo sem as imagens (só os hashes e a opção dos selos contam), para comparar o congelado com o atual.</summary>
    private static string Fingerprint(ProposalDocumentTemplateDto template)
    {
        var logo = template.LogoDataUrl;
        var seal = template.SealDataUrl;
        var inmetroSeal = template.InmetroSealDataUrl;
        template.LogoDataUrl = string.Empty;
        template.SealDataUrl = string.Empty;
        template.InmetroSealDataUrl = string.Empty;
        var json = JsonSerializer.Serialize(template, Json);
        template.LogoDataUrl = logo;
        template.SealDataUrl = seal;
        template.InmetroSealDataUrl = inmetroSeal;
        return json;
    }

    /// <summary>Modelo congelado, ou null se não há ou se o JSON gravado não é legível (aí vale o modelo atual).</summary>
    private static ProposalDocumentTemplateDto? TryReadFrozen(ProposalModel proposal)
    {
        if (!proposal.HasFrozenDocument)
        {
            return null;
        }

        try
        {
            var template = JsonSerializer.Deserialize<ProposalDocumentTemplateDto>(proposal.DocumentSnapshotJson!, Json);
            return string.IsNullOrWhiteSpace(template?.LegalName) ? null : template;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
