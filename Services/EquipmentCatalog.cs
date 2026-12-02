namespace Services;

using Data;
using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;

/// <summary>
/// Regras de gravação do equipamento compartilhadas pela tela de equipamentos e pelo cadastro de serviço:
/// resolve modelo do fabricante e tecnologias do catálogo (criando o que não existir) e detecta
/// quando o equipamento editado dentro do serviço difere do original.
/// </summary>
public class EquipmentCatalog
{
    private readonly AppDbContext _context;

    public EquipmentCatalog(AppDbContext context)
    {
        _context = context;
    }

    public static IQueryable<EquipmentModel> WithDetails(IQueryable<EquipmentModel> query) =>
        query
            .Include(e => e.Photos)
            .Include(e => e.Technologies)
            .Include(e => e.Manufacturer)
            .AsSplitQuery();

    public async Task<TechnologyModel> ResolveTechnologyAsync(Guid? technologyId, string? name)
    {
        if (technologyId is { } id && id != Guid.Empty)
        {
            var byId = _context.Technologies.Local.FirstOrDefault(t => t.Id == id)
                ?? await _context.Technologies.FirstOrDefaultAsync(t => t.Id == id);
            if (byId != null)
            {
                return byId;
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Tecnologia não encontrada.");
            }
        }

        var normalized = TechnologyModel.Normalize(name);
        var lower = normalized.ToLower();
        var existing = _context.Technologies.Local.FirstOrDefault(t => t.Name.ToLower() == lower)
            ?? await _context.Technologies.FirstOrDefaultAsync(t => t.Name.ToLower() == lower);
        if (existing != null)
        {
            return existing;
        }

        var created = new TechnologyModel(normalized);
        _context.Technologies.Add(created);
        return created;
    }

    public async Task<ManufacturerModelEntry> ResolveModelAsync(Guid manufacturerId, string? name)
    {
        var normalized = ManufacturerModelEntry.Normalize(name);
        var lower = normalized.ToLower();
        var existing = _context.ManufacturerModels.Local
                .FirstOrDefault(m => m.ManufacturerId == manufacturerId && m.Name.ToLower() == lower)
            ?? await _context.ManufacturerModels
                .FirstOrDefaultAsync(m => m.ManufacturerId == manufacturerId && m.Name.ToLower() == lower);
        if (existing != null)
        {
            return existing;
        }

        var created = new ManufacturerModelEntry(manufacturerId, normalized);
        _context.ManufacturerModels.Add(created);
        return created;
    }

    private async Task<List<(TechnologyModel Technology, string? Scope)>> ResolveTechnologiesAsync(
        IEnumerable<EquipmentTechnologyRequest>? technologies)
    {
        var resolved = new List<(TechnologyModel, string?)>();
        foreach (var item in technologies ?? [])
        {
            resolved.Add((await ResolveTechnologyAsync(item.TechnologyId, item.Name), item.Scope));
        }

        return resolved;
    }

    private async Task EnsureManufacturerAsync(Guid manufacturerId)
    {
        if (!await _context.Manufacturers.AnyAsync(m => m.Id == manufacturerId))
        {
            throw new ArgumentException("Fabricante não encontrado.");
        }
    }

    public async Task<EquipmentModel> CreateAsync(CreateEquipmentRequest req, Guid? sourceEquipmentId = null)
    {
        ArgumentNullException.ThrowIfNull(req);
        await EnsureManufacturerAsync(req.ManufacturerId);
        var model = await ResolveModelAsync(req.ManufacturerId, req.Model);
        var entity = new EquipmentModel(req.Name, req.ManufacturerId, model, req.Type, req.IsAccredited, req.IsActive, sourceEquipmentId);
        entity.SyncTechnologies(await ResolveTechnologiesAsync(req.Technologies));
        _context.Equipments.Add(entity);
        return entity;
    }

    public async Task UpdateAsync(EquipmentModel entity, CreateEquipmentRequest req)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(req);
        await EnsureManufacturerAsync(req.ManufacturerId);
        var model = await ResolveModelAsync(req.ManufacturerId, req.Model);
        entity.UpdateDetails(req.Name, req.ManufacturerId, model, req.Type, req.IsAccredited);
        var removed = entity.SyncTechnologies(await ResolveTechnologiesAsync(req.Technologies));
        _context.EquipmentTechnologies.RemoveRange(removed);
        if (req.IsActive != entity.IsActive)
        {
            if (req.IsActive) entity.Activate();
            else entity.Deactivate();
        }
    }

    /// <summary>
    /// Usa o equipamento selecionado no serviço como está, ou cria uma nova instância dele quando
    /// algum campo foi alterado dentro do serviço. O equipamento original nunca é modificado.
    /// </summary>
    public async Task<(EquipmentModel Equipment, bool Created)> ResolveForServiceAsync(Guid? equipmentId, CreateEquipmentRequest? payload)
    {
        EquipmentModel? original = null;
        if (equipmentId is { } id && id != Guid.Empty)
        {
            original = await _context.Equipments
                .Include(e => e.Technologies)
                .Include(e => e.Manufacturer)
                .FirstOrDefaultAsync(e => e.Id == id)
                ?? throw new ArgumentException("Equipamento não encontrado.");
        }

        if (payload == null)
        {
            return original != null
                ? (original, false)
                : throw new ArgumentException("Equipamento é obrigatório.");
        }

        if (original != null && !Differs(original, payload))
        {
            return (original, false);
        }

        var created = await CreateAsync(payload, original?.Id);
        if (original != null)
        {
            // A nova instância herda as fotos do equipamento de origem.
            var photos = await _context.EquipmentPhotos.AsNoTracking().Where(p => p.EquipmentId == original.Id && !p.IsDeleted).ToListAsync();
            foreach (var photo in photos)
            {
                _context.EquipmentPhotos.Add(photo.CopyTo(created.Id));
            }
        }

        return (created, true);
    }

    public static bool Differs(EquipmentModel equipment, CreateEquipmentRequest payload)
    {
        static string Key(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant();
        static string Text(string? value) => (value ?? string.Empty).Trim();

        if (Key(equipment.Name) != Key(payload.Name)
            || equipment.ManufacturerId != payload.ManufacturerId
            || Key(equipment.Model) != Key(payload.Model)
            || equipment.Type != payload.Type
            || equipment.IsAccredited != payload.IsAccredited)
        {
            return true;
        }

        var current = equipment.Technologies
            .Select(t => (Key(t.Name), Text(t.Description)))
            .OrderBy(t => t.Item1)
            .ToList();
        var requested = (payload.Technologies ?? [])
            .Select(t => (Key(t.Name), Text(t.Scope)))
            .OrderBy(t => t.Item1)
            .ToList();
        return !current.SequenceEqual(requested);
    }
}
