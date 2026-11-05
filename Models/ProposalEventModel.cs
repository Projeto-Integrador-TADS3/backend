namespace Models;

using Models.Enums;

/// <summary>Linha do tempo da proposta (criação, revisão, mudança de status/etapa).</summary>
public class ProposalEventModel : BaseModel
{
    public Guid ProposalId { get; private set; }
    public ProposalModel? Proposal { get; private set; }
    public ProposalEventType Type { get; private set; }
    public string? FromValue { get; private set; }
    public string? ToValue { get; private set; }
    public Guid? UserId { get; private set; }
    public string UserName { get; private set; } = string.Empty;

    public ProposalEventModel(Guid proposalId, ProposalEventType type, string? fromValue, string? toValue, Guid? userId, string? userName)
    {
        if (proposalId == Guid.Empty)
        {
            throw new ArgumentException("Proposta é obrigatória.");
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("Tipo de evento inválido.");
        }

        ProposalId = proposalId;
        Type = type;
        FromValue = fromValue;
        ToValue = toValue;
        UserId = userId;
        var name = string.IsNullOrWhiteSpace(userName) ? "Sistema" : userName.Trim();
        UserName = name.Length > 120 ? name[..120] : name;
    }

    private ProposalEventModel()
    {
    }
}
