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

    // Colunas técnicas que guardam JSON (texto congelado do documento, ajustes, modelo) são blobs enormes
    // e ilegíveis num histórico de campos; a mudança já aparece na linha do tempo da proposta e nas versões do modelo.
    private static bool IsAuditIgnored(string propertyName) =>
        AuditIgnoredProperties.Contains(propertyName) || propertyName.EndsWith("Json", StringComparison.Ordinal);

    /// <summary>Texto estável para o histórico: datas em ISO-8601 UTC (o front localiza) e números sem cultura.</summary>
    private static string? FormatAuditValue(object? value) => value switch
    {
        null => null,
        DateTime date => (date.Kind == DateTimeKind.Local ? date.ToUniversalTime() : DateTime.SpecifyKind(date, DateTimeKind.Utc))
            .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture),
        DateTimeOffset date => date.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString()
    };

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
    public DbSet<TechnologyModel> Technologies => Set<TechnologyModel>();
    public DbSet<ManufacturerModelEntry> ManufacturerModels => Set<ManufacturerModelEntry>();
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
    public DbSet<ProposalEditLockModel> ProposalEditLocks => Set<ProposalEditLockModel>();
    public DbSet<LaboratoryModel> Laboratories => Set<LaboratoryModel>();
    public DbSet<CertificationBodyModel> CertificationBodies => Set<CertificationBodyModel>();
    public DbSet<ProposalDocumentSettingsModel> ProposalDocumentSettings => Set<ProposalDocumentSettingsModel>();
    public DbSet<DocumentLogoModel> DocumentLogos => Set<DocumentLogoModel>();

    // O MySQL devolve DateTime sem Kind; marcar como UTC faz o JSON sair com "Z".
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
                && e.Entity is not ProposalEventModel
                && e.Entity is not ProposalEditLockModel
                && e.Entity is not DocumentLogoModel)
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
                if (!property.IsModified || IsAuditIgnored(property.Metadata.Name))
                {
                    continue;
                }

                var oldValue = FormatAuditValue(property.OriginalValue);
                var newValue = FormatAuditValue(property.CurrentValue);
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
