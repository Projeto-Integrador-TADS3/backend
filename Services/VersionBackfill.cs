namespace Services;

using System.Text.Json;
using Data;
using Microsoft.EntityFrameworkCore;
using Models;

/// <summary>
/// Cadastros que já existiam antes do versionamento não têm nenhuma foto no histórico.
/// Na subida da API, grava a foto da versão atual de cada um que ainda não tem.
/// </summary>
public static class VersionBackfill
{
    private const string SystemUser = "Sistema (versão inicial)";

    public static async Task RunAsync(AppDbContext context, CancellationToken cancellationToken = default)
    {
        await BackfillAsync(context, context.Equipments.Include(x => x.Technologies), cancellationToken);
        await BackfillAsync(context, context.Services.Include(x => x.RoleHours), cancellationToken);
        await BackfillAsync(context, context.CriticalAnalyses, cancellationToken);
        await BackfillAsync(context, context.Companies.Include(x => x.Contacts), cancellationToken);
        await BackfillAsync(context, context.Manufacturers, cancellationToken);
    }

    private static async Task BackfillAsync<T>(AppDbContext context, IQueryable<T> query, CancellationToken cancellationToken)
        where T : class, IVersionedEntity
    {
        var entityName = AppDbContext.VersionEntityName(typeof(T));
        var versionedIds = context.EntityVersions
            .Where(v => v.EntityName == entityName)
            .Select(v => v.EntityId);

        var missing = await query
            .AsNoTracking()
            .AsSplitQuery()
            .Where(x => !versionedIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        if (missing.Count == 0)
        {
            return;
        }

        foreach (var entity in missing)
        {
            context.EntityVersions.Add(new EntityVersionModel(
                entityName,
                entity.Id,
                entity.Version,
                JsonSerializer.Serialize(entity.BuildVersionSnapshot(), AppDbContext.SnapshotJsonOptions),
                null,
                SystemUser));
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
