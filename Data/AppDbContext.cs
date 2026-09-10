namespace Data;

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;

public class AppDbContext : DbContext
{
    private static readonly HashSet<string> AuditIgnoredProperties = new() { "UpdatedAt", "PasswordHash" };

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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var auditEntries = BuildAuditEntries();
        if (auditEntries.Count > 0)
        {
            AuditLogs.AddRange(auditEntries);
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    private List<AuditLogModel> BuildAuditEntries()
    {
        var trackedEntries = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && e.Entity is not AuditLogModel
                && e.Entity is not RefreshToken
                && e.Entity is not ProposalSequenceModel)
            .ToList();

        var logs = new List<AuditLogModel>();
        if (trackedEntries.Count == 0)
        {
            return logs;
        }

        var user = _httpContextAccessor.HttpContext?.User;
        Guid? changedByUserId = null;
        var sub = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(sub) && Guid.TryParse(sub, out var parsedUserId))
        {
            changedByUserId = parsedUserId;
        }

        var changedByUserName = user?.FindFirst(ClaimTypes.Name)?.Value;
        if (string.IsNullOrWhiteSpace(changedByUserName))
        {
            changedByUserName = "Sistema";
        }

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
