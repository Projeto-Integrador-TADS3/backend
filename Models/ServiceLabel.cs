namespace Models;

using Models.Enums;

/// <summary>
/// O serviço não tem mais descrição própria: ele é identificado pelo tipo do equipamento
/// (Ensaio/Calibração), pela tecnologia e pelo equipamento.
/// </summary>
public static class ServiceLabel
{
    public static string EquipmentTypeLabel(EquipmentType type) => type switch
    {
        EquipmentType.Ensaio => "Ensaio",
        EquipmentType.Calibracao => "Calibração",
        _ => "Serviço"
    };

    public static string Describe(EquipmentType? equipmentType, string? technologyName, string? equipmentName = null)
    {
        var prefix = equipmentType.HasValue ? EquipmentTypeLabel(equipmentType.Value) : "Serviço";
        var parts = new[] { technologyName, equipmentName }
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p!.Trim());
        var suffix = string.Join(" — ", parts);
        return suffix.Length == 0 ? prefix : $"{prefix} de {suffix}";
    }

    public static string Describe(ServiceModel service, EquipmentModel? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        var eq = equipment ?? service.Equipment;
        var technologyName = service.Technology?.Name
            ?? eq?.Technologies.FirstOrDefault(t => t.TechnologyId == service.TechnologyId)?.Name;
        return Describe(eq?.Type, technologyName, eq?.Name);
    }
}
