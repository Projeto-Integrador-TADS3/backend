namespace DTOs;

using System.Text.Json.Nodes;

public class EntityVersionDto
{
    public Guid Id { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public int Version { get; set; }
    public string ChangedByUserName { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public JsonNode? Snapshot { get; set; }
}
