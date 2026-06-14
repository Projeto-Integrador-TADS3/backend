namespace DTOs;

public class EquipmentPhotoDto
{
    public Guid Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int Order { get; set; }
}
