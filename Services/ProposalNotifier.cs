namespace Services;

using Hubs;
using Microsoft.AspNetCore.SignalR;
using Models;
using Models.Enums;

public class ProposalNotifier
{
    private readonly IHubContext<ProposalsHub> _hub;
    private readonly ILogger<ProposalNotifier> _logger;
    private readonly Analytics.AnalyticsCache _analyticsCache;

    public ProposalNotifier(IHubContext<ProposalsHub> hub, ILogger<ProposalNotifier> logger, Analytics.AnalyticsCache analyticsCache)
    {
        _hub = hub;
        _logger = logger;
        _analyticsCache = analyticsCache;
    }

    public async Task NotifyAsync(ProposalModel proposal, ProposalChangeAction action)
    {
        _analyticsCache.Invalidate();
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
            _logger.LogWarning(ex, "Falha ao notificar alteração da proposta {ProposalId}", proposal.Id);
        }
    }

    public async Task NotifyLockAsync(string code, Guid proposalId, ProposalEditLockModel? editLock)
    {
        try
        {
            await _hub.Clients.All.SendAsync(ProposalsHub.ProposalLockChanged, new
            {
                proposalId,
                code,
                userId = editLock?.UserId,
                userName = editLock?.UserName,
                acquiredAt = editLock?.AcquiredAt,
                expiresAt = editLock?.ExpiresAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao notificar a trava de edição da proposta {ProposalId}", proposalId);
        }
    }
}
