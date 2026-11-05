namespace Models;

/// <summary>
/// Cadastro com histórico de versões. A cada alteração salva, o número de versão
/// sobe e uma foto completa (com filhos) é gravada em <see cref="EntityVersionModel"/>.
/// </summary>
public interface IVersionedEntity
{
    Guid Id { get; }
    int Version { get; }
    void IncrementVersion();
    object BuildVersionSnapshot();
}
