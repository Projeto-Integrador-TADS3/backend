namespace Models;

public interface IVersionedEntity
{
    Guid Id { get; }
    int Version { get; }
    void IncrementVersion();
    object BuildVersionSnapshot();
}
