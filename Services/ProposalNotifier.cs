namespace Services;

using Hubs;
using Microsoft.AspNetCore.SignalR;
using Models;
using Models.Enums;

public class ProposalNotifier
{
    private readonly IHubContext<ProposalsHub> _hub;
    private readonly ILogger<ProposalNotifier> _logger;

    public ProposalNotifier(IHubContext<ProposalsHub> hub, ILogger<ProposalNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task NotifyAsync(ProposalModel proposal, ProposalChangeAction action)
    {
        try
        {
            await _hub.Clients.All.SendAsync(ProposalsHub.ProposalChanged, new
            {
                proposalId = proposal.Id,
                code = proposal.Code,
                revision = proposal.Revision,
                clientId = proposal.CompanyId,
                status = (int)proposal.Status,
                stage = (int)proposal.Stage,
                action = action.ToString().ToLowerInvariant(),
                at = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            // Tempo real é melhor esforço: a operação já foi salva.
            _logger.LogWarning(ex, "Falha ao notificar alteração da proposta {ProposalId}", proposal.Id);
        }
    }
}
