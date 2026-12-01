namespace Controllers;

using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;
using Utils;

/// <summary>Modelo da proposta: empresa, logo, selos Anatel e Inmetro, textos, cláusulas e responsáveis técnicos. Só Admin.</summary>
[ApiController]
[Route("api/proposal-document-settings")]
[Produces("application/json")]
[Authorize(Roles = "Admin")]
public class ProposalDocumentSettingsController : ControllerBase
{
    private const int MaxImageRequestBytes = 1024 * 1024;

    private readonly ProposalDocumentSettingsService _settings;

    public ProposalDocumentSettingsController(ProposalDocumentSettingsService settings)
    {
        _settings = settings;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> Get() => Ok(await _settings.GetSettingsAsync());

    [HttpPut]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> Save([FromBody] SaveProposalDocumentSettingsRequest req) =>
        Ok(await _settings.SaveSettingsAsync(req, User));

    [HttpGet("versions")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ProposalDocumentVersionDto>))]
    public async Task<ActionResult<IEnumerable<ProposalDocumentVersionDto>>> GetVersions() => Ok(await _settings.GetVersionsAsync());

    [HttpPost("restore")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> Restore([FromBody] RestoreProposalDocumentSettingsRequest req) =>
        Ok(await _settings.RestoreAsync(req, User));

    /// <summary>Logo da empresa (PNG ou JPG, até 256 KB). O tipo e o tamanho são conferidos pelo conteúdo do arquivo.</summary>
    [HttpPut("logo")]
    [RequestSizeLimit(MaxImageRequestBytes)]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> UploadLogo(IFormFile? file, [FromQuery] int? version)
    {
        if (file == null)
        {
            throw new DomainException("Selecione o arquivo da logo.");
        }

        return Ok(await _settings.SaveLogoAsync(await ReadAsync(file), version, User));
    }

    [HttpDelete("logo")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> RemoveLogo([FromQuery] int? version) =>
        Ok(await _settings.RemoveLogoAsync(version, User));

    /// <summary>Imagem do selo Anatel (PNG ou JPG, até 256 KB), mostrada ao lado do entregável "Selo Anatel". Mesmas regras da logo.</summary>
    [HttpPut("seal")]
    [RequestSizeLimit(MaxImageRequestBytes)]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> UploadSeal(IFormFile? file, [FromQuery] int? version)
    {
        if (file == null)
        {
            throw new DomainException("Selecione o arquivo do selo.");
        }

        return Ok(await _settings.SaveSealAsync(await ReadAsync(file), version, User));
    }

    /// <summary>Remove a imagem do selo e desliga "mostrar só a imagem".</summary>
    [HttpDelete("seal")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> RemoveSeal([FromQuery] int? version) =>
        Ok(await _settings.RemoveSealAsync(version, User));

    /// <summary>Imagem do selo Inmetro (PNG ou JPG, até 256 KB), mostrada ao lado do entregável "Selo Inmetro". Mesmas regras do selo Anatel.</summary>
    [HttpPut("inmetro-seal")]
    [RequestSizeLimit(MaxImageRequestBytes)]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> UploadInmetroSeal(IFormFile? file, [FromQuery] int? version)
    {
        if (file == null)
        {
            throw new DomainException("Selecione o arquivo do selo do Inmetro.");
        }

        return Ok(await _settings.SaveInmetroSealAsync(await ReadAsync(file), version, User));
    }

    /// <summary>Remove a imagem do selo Inmetro; sem nenhuma imagem de selo, desliga "mostrar só a imagem".</summary>
    [HttpDelete("inmetro-seal")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentSettingsDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentSettingsDto>> RemoveInmetroSeal([FromQuery] int? version) =>
        Ok(await _settings.RemoveInmetroSealAsync(version, User));

    private static async Task<byte[]> ReadAsync(IFormFile file)
    {
        await using var stream = file.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        return buffer.ToArray();
    }
}
