namespace Controllers;

using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

/// <summary>Documento imprimível da proposta (tem valores: só Comercial e Admin).</summary>
[ApiController]
[Route("api/proposals/{id:guid}/document")]
[Produces("application/json")]
[Authorize(Roles = "Comercial,Admin")]
public class ProposalDocumentsController : ControllerBase
{
    private readonly ProposalDocumentService _documents;

    public ProposalDocumentsController(ProposalDocumentService documents)
    {
        _documents = documents;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentDto>> Get([FromRoute] Guid id)
    {
        var proposal = await _documents.LoadProposalAsync(id, tracking: false);
        return Ok(await _documents.BuildAsync(proposal, DateTime.UtcNow));
    }

    [HttpPost("generate")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentDto>> Generate([FromRoute] Guid id, [FromBody] GenerateProposalDocumentRequest? req) =>
        Ok(await _documents.GenerateAsync(id, req?.Refresh ?? false, User));

    [HttpPut("content")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentDto>> SaveContent([FromRoute] Guid id, [FromBody] SaveProposalDocumentOverrideRequest req) =>
        Ok(await _documents.SaveOverrideAsync(id, req, User));

    [HttpDelete("content")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentDto>> ResetContent([FromRoute] Guid id) =>
        Ok(await _documents.ResetOverrideAsync(id, User));
}
