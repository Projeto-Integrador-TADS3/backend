namespace Models;

using Models.Enums;

public class ProposalModel : BaseModel
{
    public Guid CompanyId { get; private set; }
    public CompanyModel? Company { get; private set; }
    public Guid UserId { get; private set; }
    public UserModel? User { get; private set; }
    public ProposalStatus Status { get; private set; }
    public ProposalStage Stage { get; private set; }
    public decimal TotalPrice { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public DateTime? ApprovedAt { get; private set; }

    public ICollection<ProposalServiceModel> ProposalServices { get; private set; } = new List<ProposalServiceModel>();

    public ProposalModel(Guid companyId, Guid userId, string code)
    {
        SetCompanyId(companyId);
        SetUserId(userId);
        SetCode(code);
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

        var item = new ProposalServiceModel(
            Id,
            service.Id,
            service.Price,
            service.BasePrice,
            service.FinancialPrice,
            service.CommercialPrice,
            service.CommercialWeight);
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
        if (status == ProposalStatus.Aprovada)
        {
            ApprovedAt ??= DateTime.UtcNow;
        }
        else
        {
            ApprovedAt = null;
        }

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
        SetCompanyId(clientId);
        Touch();
    }

    public void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Código da proposta é obrigatório.");
        }

        Code = code.Trim();
    }

    public void UpdateOwner(Guid userId)
    {
        SetUserId(userId);
        Touch();
    }

    private void SetCompanyId(Guid companyId)
    {
        if (companyId == Guid.Empty)
        {
            throw new ArgumentException("Cliente é obrigatório.");
        }

        CompanyId = companyId;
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
