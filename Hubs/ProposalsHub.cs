namespace Hubs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Canal de tempo real das propostas. O servidor envia "proposalChanged" a cada
/// criação, revisão, mudança de status/etapa ou exclusão. Nunca envia valores.
/// </summary>
[Authorize]
public class ProposalsHub : Hub
{
    public const string Route = "/hubs/proposals";
    public const string ProposalChanged = "proposalChanged";
}
