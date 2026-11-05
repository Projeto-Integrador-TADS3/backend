namespace Models.Enums;

/// <summary>Ação enviada no evento de tempo real "proposalChanged".</summary>
public enum ProposalChangeAction
{
    Created,
    Revised,
    Status,
    Stage,
    Deleted
}
