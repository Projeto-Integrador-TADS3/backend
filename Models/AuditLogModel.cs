using Models.Enums;

namespace Models;

public class AuditLogModel
{
    public Guid Id { get; private set; }
    public string EntityName { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public AuditAction Action { get; private set; }
    public string? PropertyName { get; private set; }
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }
    public Guid? ChangedByUserId { get; private set; }
    public string ChangedByUserName { get; private set; } = string.Empty;
    public DateTime ChangedAt { get; private set; }

    public AuditLogModel(
        string entityName,
        Guid entityId,
        AuditAction action,
        Guid? changedByUserId,
        string changedByUserName,
        string? propertyName = null,
        string? oldValue = null,
        string? newValue = null)
    {
        Id = Guid.NewGuid();
        EntityName = entityName;
        EntityId = entityId;
        Action = action;
        PropertyName = propertyName;
        OldValue = oldValue;
        NewValue = newValue;
        ChangedByUserId = changedByUserId;
        ChangedByUserName = changedByUserName;
        ChangedAt = DateTime.UtcNow;
    }

    private AuditLogModel()
    {
    }
}
