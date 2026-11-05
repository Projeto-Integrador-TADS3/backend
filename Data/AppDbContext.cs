namespace Data;

using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;

public class AppDbContext : DbContext
{
    private static readonly HashSet<string> AuditIgnoredProperties = new() { "UpdatedAt", "PasswordHash", "Version" };

    public static readonly JsonSerializerOptions SnapshotJsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpContextAccessor _httpContextAccessor;

    public AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor httpContextAccessor) : base(options)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public DbSet<UserModel> Users => Set<UserModel>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<CompanyModel> Companies => Set<CompanyModel>();
    public DbSet<ContactModel> Contacts => Set<ContactModel>();
    public DbSet<ManufacturerModel> Manufacturers => Set<ManufacturerModel>();
    public DbSet<EquipmentModel> Equipments => Set<EquipmentModel>();
    public DbSet<EquipmentPhotoModel> EquipmentPhotos => Set<EquipmentPhotoModel>();
    public DbSet<CriticalAnalysisModel> CriticalAnalyses => Set<CriticalAnalysisModel>();
    public DbSet<ServiceModel> Services => Set<ServiceModel>();
    public DbSet<ServiceRoleHourModel> ServiceRoleHours => Set<ServiceRoleHourModel>();
    public DbSet<ProposalModel> Proposals => Set<ProposalModel>();
    public DbSet<ProposalServiceModel> ProposalServices => Set<ProposalServiceModel>();
    public DbSet<ProposalSequenceModel> ProposalSequences => Set<ProposalSequenceModel>();
    public DbSet<AuditLogModel> AuditLogs => Set<AuditLogModel>();
    public DbSet<EquipmentTechnologyModel> EquipmentTechnologies => Set<EquipmentTechnologyModel>();
    public DbSet<ProposalItemModel> ProposalItems => Set<ProposalItemModel>();
    public DbSet<ProposalEventModel> ProposalEvents => Set<ProposalEventModel>();
    public DbSet<EntityVersionModel> EntityVersions => Set<EntityVersionModel>();

    /// <summary>
    /// Todas as datas são gravadas em UTC. O MySQL devolve DateTime sem "Kind"; marcamos como
    /// UTC na leitura para o JSON sair com "Z" e o navegador converter para o horário local.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private sealed class NullableUtcDateTimeConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
        v => v.HasValue && v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : v,
        v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    /// <summary>Nome público usado no histórico de versões (ex.: CompanyModel → "Client").</summary>
    public static string VersionEntityName(Type type) => type.Name switch
    {
        nameof(CompanyModel) => "Client",
        var name when name.EndsWith("Model") => name[..^"Model".Length],
        var name => name
    };

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var versionEntries = BuildVersionEntries();
        if (versionEntries.Count > 0)
        {
            EntityVersions.AddRange(versionEntries);
        }

        var auditEntries = BuildAuditEntries();
        if (auditEntries.Count > 0)
        {
            AuditLogs.AddRange(auditEntries);
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    private (Guid? UserId, string UserName) ResolveActor()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        return user == null ? (null, "Sistema") : (Utils.ClaimsPrincipalExtensions.GetUserId(user), Utils.ClaimsPrincipalExtensions.GetUserName(user));
    }

    /// <summary>
    /// Para cada cadastro versionado criado ou alterado, sobe o número de versão
    /// e grava uma foto completa do estado novo.
    /// </summary>
    private List<EntityVersionModel> BuildVersionEntries()
    {
        var entries = ChangeTracker.Entries<IVersionedEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .ToList();

        var versions = new List<EntityVersionModel>();
        if (entries.Count == 0)
        {
            return versions;
        }

        var (userId, userName) = ResolveActor();
        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.IncrementVersion();
            }

            versions.Add(new EntityVersionModel(
                VersionEntityName(entry.Entity.GetType()),
                entry.Entity.Id,
                entry.Entity.Version,
                JsonSerializer.Serialize(entry.Entity.BuildVersionSnapshot(), SnapshotJsonOptions),
                userId,
                userName));
        }

        return versions;
    }

    private List<AuditLogModel> BuildAuditEntries()
    {
        var trackedEntries = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && e.Entity is not AuditLogModel
                && e.Entity is not RefreshToken
                && e.Entity is not ProposalSequenceModel
                && e.Entity is not EntityVersionModel
                && e.Entity is not ProposalEventModel)
            .ToList();

        var logs = new List<AuditLogModel>();
        if (trackedEntries.Count == 0)
        {
            return logs;
        }

        var (changedByUserId, changedByUserName) = ResolveActor();

        foreach (var entry in trackedEntries)
        {
            var entityName = entry.Entity.GetType().Name;
            if (entityName.EndsWith("Model"))
            {
                entityName = entityName[..^"Model".Length];
            }

            var entityId = entry.Property("Id").CurrentValue is Guid id ? id : Guid.Empty;

            if (entry.State == EntityState.Added)
            {
                logs.Add(new AuditLogModel(entityName, entityId, AuditAction.Created, changedByUserId, changedByUserName));
                continue;
            }

            if (entry.State == EntityState.Deleted)
            {
                logs.Add(new AuditLogModel(entityName, entityId, AuditAction.Deleted, changedByUserId, changedByUserName));
                continue;
            }

            foreach (var property in entry.Properties)
            {
                if (!property.IsModified || AuditIgnoredProperties.Contains(property.Metadata.Name))
                {
                    continue;
                }

                var oldValue = property.OriginalValue?.ToString();
                var newValue = property.CurrentValue?.ToString();
                if (oldValue == newValue)
                {
                    continue;
                }

                logs.Add(new AuditLogModel(
                    entityName,
                    entityId,
                    AuditAction.Updated,
                    changedByUserId,
                    changedByUserName,
                    property.Metadata.Name,
                    oldValue,
                    newValue));
            }
        }

        return logs;
    }
}
