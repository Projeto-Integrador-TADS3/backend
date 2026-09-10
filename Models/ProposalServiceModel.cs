namespace Models;

public class ProposalServiceModel : BaseModel
{
    public Guid ProposalId { get; private set; }
    public ProposalModel? Proposal { get; private set; }
    public Guid ServiceId { get; private set; }
    public ServiceModel? Service { get; private set; }
    public decimal PriceAtTime { get; private set; }
    public decimal BasePriceAtTime { get; private set; }
    public decimal FinancialPriceAtTime { get; private set; }
    public decimal CommercialPriceAtTime { get; private set; }
    public decimal CommercialWeightAtTime { get; private set; }

    public ProposalServiceModel(
        Guid proposalId,
        Guid serviceId,
        decimal priceAtTime,
        decimal basePriceAtTime = 0m,
        decimal financialPriceAtTime = 0m,
        decimal commercialPriceAtTime = 0m,
        decimal commercialWeightAtTime = 100m)
    {
        SetProposalId(proposalId);
        SetServiceId(serviceId);
        SetPriceAtTime(priceAtTime);
        BasePriceAtTime = basePriceAtTime;
        FinancialPriceAtTime = financialPriceAtTime;
        CommercialPriceAtTime = commercialPriceAtTime;
        CommercialWeightAtTime = commercialWeightAtTime;
    }

    private ProposalServiceModel()
    {
    }

    private void SetProposalId(Guid proposalId)
    {
        if (proposalId == Guid.Empty)
        {
            throw new ArgumentException("Proposta é obrigatória.");
        }

        ProposalId = proposalId;
    }

    private void SetServiceId(Guid serviceId)
    {
        if (serviceId == Guid.Empty)
        {
            throw new ArgumentException("Serviço é obrigatório.");
        }

        ServiceId = serviceId;
    }

    private void SetPriceAtTime(decimal priceAtTime)
    {
        if (priceAtTime < 0m)
        {
            throw new ArgumentException("Preço não pode ser negativo.");
        }

        PriceAtTime = priceAtTime;
    }
}
