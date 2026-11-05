namespace Models;

public class EntityVersionModel
{
    public Guid Id { get; private set; }
    public string EntityName { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public int Version { get; private set; }
    public string SnapshotJson { get; private set; } = "{}";
    public Guid? ChangedByUserId { get; private set; }
    public string ChangedByUserName { get; private set; } = string.Empty;
    public DateTime ChangedAt { get; private set; }

    public EntityVersionModel(
        string entityName,
        Guid entityId,
        int version,
        string snapshotJson,
        Guid? changedByUserId,
        string changedByUserName)
    {
        Id = Guid.NewGuid();
        EntityName = entityName;
        EntityId = entityId;
        Version = version;
        SnapshotJson = snapshotJson;
        ChangedByUserId = changedByUserId;
        ChangedByUserName = changedByUserName;
        ChangedAt = DateTime.UtcNow;
    }

    private EntityVersionModel()
    {
    }
}
