namespace Services.Storage;

/// <summary>Convenção de chaves de arquivo, igual para todos os provedores de armazenamento.</summary>
public static class StorageKeys
{
    /// <summary>Monta a chave canônica: {entity}/{entityId}/{newGuid}.{ext}</summary>
    public static string Build(string entity, Guid entityId, string fileExtension)
    {
        var ext = fileExtension.TrimStart('.').ToLowerInvariant();
        return $"{entity}/{entityId}/{Guid.NewGuid():N}.{ext}";
    }
}
