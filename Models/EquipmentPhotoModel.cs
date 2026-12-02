namespace Models;

public class EquipmentPhotoModel : BaseModel
{
    public Guid EquipmentId { get; private set; }
    public EquipmentModel? Equipment { get; private set; }

    public string S3Key { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }

    public bool IsPrimary { get; private set; }
    public int Order { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private EquipmentPhotoModel() { }

    public static EquipmentPhotoModel Create(
        Guid equipmentId,
        string s3Key,
        string contentType,
        long sizeBytes,
        bool isPrimary,
        int order)
    {
        if (string.IsNullOrWhiteSpace(s3Key))
        {
            throw new ArgumentException("Chave S3 é obrigatória.");
        }

        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("Tipo de conteúdo é obrigatório.");
        }

        return new EquipmentPhotoModel
        {
            EquipmentId = equipmentId,
            S3Key = s3Key,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            IsPrimary = isPrimary,
            Order = order,
            IsDeleted = false
        };
    }

    /// <summary>Copia a foto (mesmo arquivo) para outra instância do equipamento.</summary>
    public EquipmentPhotoModel CopyTo(Guid equipmentId) =>
        Create(equipmentId, S3Key, ContentType, SizeBytes, IsPrimary, Order);

    public void Promote()
    {
        IsPrimary = true;
        Touch();
    }

    public void Demote()
    {
        IsPrimary = false;
        Touch();
    }

    public void Reorder(int order)
    {
        if (order < 0) throw new ArgumentException("A ordem deve ser maior ou igual a 0.");
        Order = order;
        Touch();
    }

    public void SoftDelete()
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }
}
