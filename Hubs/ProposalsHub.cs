namespace Hubs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

[Authorize]
public class ProposalsHub : Hub
{
    public const string Route = "/hubs/proposals";
    public const string ProposalChanged = "proposalChanged";
    public const string ProposalLockChanged = "proposalLockChanged";
}
