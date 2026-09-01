namespace Models;

using Models.Enums;

public class ProposalModel : BaseModel
{
    public Guid ClientId { get; private set; }
    public ClientModel? Client { get; private set; }
    public Guid UserId { get; private set; }
    public UserModel? User { get; private set; }
    public ProposalStatus Status { get; private set; }
    public ProposalStage Stage { get; private set; }
    public decimal TotalPrice { get; private set; }

    public ICollection<ProposalServiceModel> ProposalServices { get; private set; } = new List<ProposalServiceModel>();

    public ProposalModel(Guid clientId, Guid userId)
    {
        SetClientId(clientId);
        SetUserId(userId);
        Status = ProposalStatus.Emitida;
        Stage = ProposalStage.EmAnalise;
        TotalPrice = 0m;
    }

    private ProposalModel()
    {
    }

    public ProposalServiceModel AddItem(ServiceModel service)
    {
        ArgumentNullException.ThrowIfNull(service);

        var item = new ProposalServiceModel(Id, service.Id, service.Price);
        ProposalServices.Add(item);
        RecalculateTotalPrice();
        return item;
    }

    public void RecalculateTotalPrice()
    {
        TotalPrice = ProposalServices.Sum(x => x.PriceAtTime);
        Touch();
    }

    public void UpdateStatus(ProposalStatus status)
    {
        if (!Enum.IsDefined(typeof(ProposalStatus), status))
        {
            throw new ArgumentException("Status de proposta inválido.");
        }

        Status = status;
        Touch();
    }

    public void MarkAsApproved()
    {
        UpdateStatus(ProposalStatus.Aprovada);
    }

    public void MarkAsRejected()
    {
        UpdateStatus(ProposalStatus.Reprovada);
    }

    public void UpdateStage(ProposalStage stage)
    {
        if (!Enum.IsDefined(typeof(ProposalStage), stage))
        {
            throw new ArgumentException("Estágio de proposta inválido.");
        }

        Stage = stage;
        Touch();
    }

    public void UpdateClient(Guid clientId)
    {
        SetClientId(clientId);
        Touch();
    }

    public void UpdateOwner(Guid userId)
    {
        SetUserId(userId);
        Touch();
    }

    private void SetClientId(Guid clientId)
    {
        if (clientId == Guid.Empty)
        {
            throw new ArgumentException("Cliente é obrigatório.");
        }

        ClientId = clientId;
    }

    private void SetUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Usuário é obrigatório.");
        }

        UserId = userId;
    }
}