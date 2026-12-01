namespace Services;

using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Data;
using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;
using Utils;

/// <summary>
/// Modelo da proposta (Admin): dados da empresa, logo, selos Anatel e Inmetro, textos, cláusulas e responsáveis técnicos.
/// Cada gravação cria uma versão no histórico; a versão que a tela carregou protege contra edição simultânea.
/// </summary>
public class ProposalDocumentSettingsService
{
    private const string SettingsEntityName = "ProposalDocumentSettings";
    private static readonly JsonSerializerOptions Json = AppDbContext.SnapshotJsonOptions;

    private readonly AppDbContext _context;

    public ProposalDocumentSettingsService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Modelo salvo (somente leitura), ou null enquanto o Admin nunca salvou.</summary>
    public Task<ProposalDocumentSettingsModel?> FindAsync() =>
        _context.ProposalDocumentSettings.AsNoTracking().FirstOrDefaultAsync();

    /// <summary>Imagem (logo ou selos) em data URL, ou vazio quando o hash é vazio ou desconhecido.</summary>
    public async Task<string> LogoDataUrlAsync(string? sha256)
    {
        if (string.IsNullOrEmpty(sha256))
        {
            return string.Empty;
        }

        var logo = await _context.DocumentLogos.AsNoTracking().FirstOrDefaultAsync(l => l.Sha256 == sha256);
        return logo?.DataUrl ?? string.Empty;
    }

    public async Task<ProposalDocumentSettingsDto> GetSettingsAsync()
    {
        var entity = await FindAsync();
        return await ToDtoAsync(entity);
    }

    public async Task<ProposalDocumentSettingsDto> SaveSettingsAsync(SaveProposalDocumentSettingsRequest req, ClaimsPrincipal user)
    {
        var data = ProposalDocumentMapper.ToData(req);
        var entity = await _context.ProposalDocumentSettings.FirstOrDefaultAsync();
        if (entity == null)
        {
            entity = new ProposalDocumentSettingsModel(data, user.GetUserName());
            _context.ProposalDocumentSettings.Add(entity);
        }
        else
        {
            EnsureCurrentVersion(entity, req.Version);
            entity.Update(data, user.GetUserName());
        }

        await _context.SaveChangesAsync();
        return await ToDtoAsync(entity);
    }

    public Task<ProposalDocumentSettingsDto> SaveLogoAsync(byte[] data, int? expectedVersion, ClaimsPrincipal user) =>
        SaveImageAsync(data, DocumentImageKind.Logo, expectedVersion, user);

    /// <summary>Imagem do selo Anatel: mesma tabela, mesmas regras e mesma checagem de versão da logo.</summary>
    public Task<ProposalDocumentSettingsDto> SaveSealAsync(byte[] data, int? expectedVersion, ClaimsPrincipal user) =>
        SaveImageAsync(data, DocumentImageKind.Seal, expectedVersion, user);

    /// <summary>Imagem do selo Inmetro: mesma tabela, mesmas regras e mesma checagem de versão do selo Anatel.</summary>
    public Task<ProposalDocumentSettingsDto> SaveInmetroSealAsync(byte[] data, int? expectedVersion, ClaimsPrincipal user) =>
        SaveImageAsync(data, DocumentImageKind.InmetroSeal, expectedVersion, user);

    private async Task<ProposalDocumentSettingsDto> SaveImageAsync(byte[] data, DocumentImageKind kind, int? expectedVersion, ClaimsPrincipal user)
    {
        var image = DocumentLogoModel.FromBytes(data, kind);
        var (entity, created) = await GetOrCreateAsync(user);
        if (!created)
        {
            EnsureCurrentVersion(entity, expectedVersion);
        }

        // A mesma imagem pode servir de logo e de selo, e propostas congeladas continuam apontando para o hash: nunca se apaga.
        if (!await _context.DocumentLogos.AnyAsync(l => l.Sha256 == image.Sha256))
        {
            _context.DocumentLogos.Add(image);
        }

        switch (kind)
        {
            case DocumentImageKind.Seal:
                entity.SetSeal(image.Sha256, user.GetUserName());
                break;
            case DocumentImageKind.InmetroSeal:
                entity.SetInmetroSeal(image.Sha256, user.GetUserName());
                break;
            default:
                entity.SetLogo(image.Sha256, user.GetUserName());
                break;
        }

        await _context.SaveChangesAsync();
        return await ToDtoAsync(entity);
    }

    public Task<ProposalDocumentSettingsDto> RemoveLogoAsync(int? expectedVersion, ClaimsPrincipal user) =>
        RemoveImageAsync(DocumentImageKind.Logo, expectedVersion, user);

    /// <summary>Remove a imagem do selo Anatel; sem nenhuma imagem de selo, desliga "mostrar só a imagem".</summary>
    public Task<ProposalDocumentSettingsDto> RemoveSealAsync(int? expectedVersion, ClaimsPrincipal user) =>
        RemoveImageAsync(DocumentImageKind.Seal, expectedVersion, user);

    /// <summary>Remove a imagem do selo Inmetro; sem nenhuma imagem de selo, desliga "mostrar só a imagem".</summary>
    public Task<ProposalDocumentSettingsDto> RemoveInmetroSealAsync(int? expectedVersion, ClaimsPrincipal user) =>
        RemoveImageAsync(DocumentImageKind.InmetroSeal, expectedVersion, user);

    private async Task<ProposalDocumentSettingsDto> RemoveImageAsync(DocumentImageKind kind, int? expectedVersion, ClaimsPrincipal user)
    {
        var entity = await _context.ProposalDocumentSettings.FirstOrDefaultAsync();
        if (entity == null)
        {
            // Modelo ainda não salvo: não há imagem para remover e não vale criar o registro só por isso.
            return ProposalDocumentMapper.ToSettingsDto(null, string.Empty, string.Empty, string.Empty);
        }

        EnsureCurrentVersion(entity, expectedVersion);
        switch (kind)
        {
            case DocumentImageKind.Seal:
                entity.RemoveSeal(user.GetUserName());
                break;
            case DocumentImageKind.InmetroSeal:
                entity.RemoveInmetroSeal(user.GetUserName());
                break;
            default:
                entity.RemoveLogo(user.GetUserName());
                break;
        }

        await _context.SaveChangesAsync();
        return await ToDtoAsync(entity);
    }

    public async Task<IReadOnlyList<ProposalDocumentVersionDto>> GetVersionsAsync()
    {
        var id = await _context.ProposalDocumentSettings.AsNoTracking().Select(s => (Guid?)s.Id).FirstOrDefaultAsync();
        if (id == null)
        {
            return Array.Empty<ProposalDocumentVersionDto>();
        }

        var versions = await _context.EntityVersions
            .AsNoTracking()
            .Where(v => v.EntityName == SettingsEntityName && v.EntityId == id)
            .OrderByDescending(v => v.Version)
            .ToListAsync();

        return versions.Select(v => new ProposalDocumentVersionDto
        {
            Version = v.Version,
            ChangedByUserName = v.ChangedByUserName,
            ChangedAt = v.ChangedAt,
            Snapshot = JsonNode.Parse(v.SnapshotJson)
        }).ToList();
    }

    /// <summary>Restaurar não apaga nada: o conteúdo da versão antiga vira uma versão nova. A logo e as imagens dos selos não fazem parte do histórico e são mantidas (a opção "só a imagem" volta junto, se ainda há imagem de algum selo).</summary>
    public async Task<ProposalDocumentSettingsDto> RestoreAsync(RestoreProposalDocumentSettingsRequest req, ClaimsPrincipal user)
    {
        var entity = await _context.ProposalDocumentSettings.FirstOrDefaultAsync()
            ?? throw new NotFoundException("O modelo ainda não foi salvo, não há versão para restaurar.");
        EnsureCurrentVersion(entity, req.CurrentVersion);

        var version = await _context.EntityVersions.AsNoTracking()
            .FirstOrDefaultAsync(v => v.EntityName == SettingsEntityName && v.EntityId == entity.Id && v.Version == req.Version)
            ?? throw new NotFoundException("Versão do modelo não encontrada.");

        ProposalDocumentSettingsData? data;
        try
        {
            data = JsonSerializer.Deserialize<ProposalDocumentSettingsData>(version.SnapshotJson, Json);
        }
        catch (JsonException)
        {
            data = null;
        }

        if (data == null)
        {
            throw new DomainException("Esta versão está em um formato que não pode ser restaurado.");
        }

        var texts = new DocumentTexts(
            ProposalDocumentSettingsModel.Merge(data.Texts?.Pt, ProposalDocumentDefaults.Texts.Pt),
            ProposalDocumentSettingsModel.Merge(data.Texts?.En, ProposalDocumentDefaults.Texts.En));
        // As imagens não voltam com a versão; a opção "só a imagem" só vale se algum selo atual tiver imagem.
        entity.Update(data with
        {
            Texts = texts,
            Signatories = data.Signatories ?? Array.Empty<DocumentSignatory>(),
            SealImageOnly = data.SealImageOnly && entity.HasAnySealImage
        }, user.GetUserName());
        await _context.SaveChangesAsync();
        return await ToDtoAsync(entity);
    }

    private async Task<ProposalDocumentSettingsDto> ToDtoAsync(ProposalDocumentSettingsModel? entity) =>
        ProposalDocumentMapper.ToSettingsDto(
            entity,
            await LogoDataUrlAsync(entity?.LogoSha256),
            await LogoDataUrlAsync(entity?.SealSha256),
            await LogoDataUrlAsync(entity?.InmetroSealSha256));

    /// <summary>Modelo salvo, ou um novo (com os padrões) na primeira gravação. <c>Created</c> dispensa a checagem de versão.</summary>
    private async Task<(ProposalDocumentSettingsModel Entity, bool Created)> GetOrCreateAsync(ClaimsPrincipal user)
    {
        var entity = await _context.ProposalDocumentSettings.FirstOrDefaultAsync();
        if (entity != null)
        {
            return (entity, false);
        }

        entity = new ProposalDocumentSettingsModel(
            new ProposalDocumentSettingsData(
                string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
                string.Empty, ProposalDocumentDefaults.ValidityDays, ProposalDocumentDefaults.Texts, Array.Empty<DocumentSignatory>()),
            user.GetUserName());
        _context.ProposalDocumentSettings.Add(entity);
        return (entity, true);
    }

    private static void EnsureCurrentVersion(ProposalDocumentSettingsModel entity, int? expected)
    {
        if (expected != entity.Version)
        {
            throw new ConflictException("O modelo foi alterado por outra pessoa. Recarregue a página para ver a versão mais recente antes de salvar.");
        }
    }
}
