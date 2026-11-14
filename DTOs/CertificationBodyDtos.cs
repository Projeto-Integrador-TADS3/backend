namespace DTOs;

using Models.Enums;

public class CertificationBodyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public CertificationBodyType Type { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class SaveCertificationBodyRequest
{
    public string Name { get; set; } = string.Empty;
    public CertificationBodyType Type { get; set; } = CertificationBodyType.OCD;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}
