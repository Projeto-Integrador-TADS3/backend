namespace Models.Enums;

/// <summary>Tipos de evento da linha do tempo (gravados como texto no banco).</summary>
public enum ProposalEventType
{
    Created,
    Revised,
    StatusChanged,
    StageChanged
}
