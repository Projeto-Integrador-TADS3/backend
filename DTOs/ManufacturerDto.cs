namespace DTOs;

public class ManufacturerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Version { get; set; }
}

public class ManufacturerModelEntryDto
{
    public Guid Id { get; set; }
    public Guid ManufacturerId { get; set; }
    public string Name { get; set; } = string.Empty;
}
