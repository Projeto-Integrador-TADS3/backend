namespace Models;

public class ProposalServiceModel : BaseModel
{
    public Guid ProposalId { get; private set; }
    public ProposalModel? Proposal { get; private set; }
    public Guid ServiceId { get; private set; }
    public ServiceModel? Service { get; private set; }
    public decimal PriceAtTime { get; private set; }

    public ProposalServiceModel(Guid proposalId, Guid serviceId, decimal priceAtTime)
    {
        SetProposalId(proposalId);
        SetServiceId(serviceId);
        SetPriceAtTime(priceAtTime);
    }

    private ProposalServiceModel()
    {
    }

    private void SetProposalId(Guid proposalId)
    {
        if (proposalId == Guid.Empty)
        {
            throw new ArgumentException("Proposal is required.", nameof(proposalId));
        }

        ProposalId = proposalId;
    }

    private void SetServiceId(Guid serviceId)
    {
        if (serviceId == Guid.Empty)
        {
            throw new ArgumentException("Service is required.", nameof(serviceId));
        }

        ServiceId = serviceId;
    }

    private void SetPriceAtTime(decimal priceAtTime)
    {
        if (priceAtTime < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(priceAtTime));
        }

        PriceAtTime = priceAtTime;
    }
}