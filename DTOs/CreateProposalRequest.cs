using System.Collections.Generic;

namespace DTOs;

public class CreateProposalRequest
{
    public Guid ClientId { get; set; }
    public Guid? UserId { get; set; }
    public List<Guid> ServiceIds { get; set; } = new List<Guid>();
}
