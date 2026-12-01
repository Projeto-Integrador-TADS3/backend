namespace Controllers;

using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

/// <summary>
/// Leitura do modelo atual do documento para Comercial e Admin. A edição do modelo continua só do Admin
/// (<c>api/proposal-document-settings</c>); aqui o comercial só lê, para ajustar textos e cláusulas de uma proposta.
/// </summary>
[ApiController]
[Route("api/proposal-document-template")]
[Produces("application/json")]
[Authorize(Roles = "Comercial,Admin")]
public class ProposalDocumentTemplateController : ControllerBase
{
    private readonly ProposalDocumentService _documents;

    public ProposalDocumentTemplateController(ProposalDocumentService documents)
    {
        _documents = documents;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentModelDto))]
    public async Task<ActionResult<ProposalDocumentModelDto>> Get() => Ok(await _documents.GetModelAsync());
}
