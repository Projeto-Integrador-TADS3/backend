namespace Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Data;
using DTOs;

[ApiController]
[Route("api/clients/{clientId:guid}/contacts")]
[Produces("application/json")]
public class ContactsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ContactsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ContactDto>>> GetAll(Guid clientId)
    {
        var companyExists = await _context.Companies.AnyAsync(x => x.Id == clientId);
        if (!companyExists)
        {
            return NotFound(new { message = "Cliente não encontrado" });
        }

        var contacts = await _context.Contacts
            .AsNoTracking()
            .Where(x => x.CompanyId == clientId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync();
        return Ok(contacts.Select(ClientsController.ToDto));
    }

    [HttpPost]
    [Authorize(Roles = "Comercial,Admin")]
    public async Task<ActionResult<ContactDto>> Create(Guid clientId, [FromBody] ContactRequest request)
    {
        // Contatos carregados: a foto da nova versão do cliente precisa de todos eles.
        var company = await _context.Companies.Include(x => x.Contacts).FirstOrDefaultAsync(x => x.Id == clientId);
        if (company == null)
        {
            return NotFound(new { message = "Cliente não encontrado" });
        }

        try
        {
            var contact = company.AddContact(request.Name, request.Email, request.Phone, request.Role);
            await _context.SaveChangesAsync();
            return Ok(ClientsController.ToDto(contact));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{contactId:guid}")]
    [Authorize(Roles = "Comercial,Admin")]
    public async Task<ActionResult<ContactDto>> Update(
        Guid clientId,
        Guid contactId,
        [FromBody] ContactRequest request)
    {
        var company = await _context.Companies.Include(x => x.Contacts).FirstOrDefaultAsync(x => x.Id == clientId);
        var contact = company?.Contacts.FirstOrDefault(x => x.Id == contactId);
        if (company == null || contact == null)
        {
            return NotFound(new { message = "Contato não encontrado" });
        }

        try
        {
            contact.UpdateDetails(request.Name, request.Email, request.Phone, request.Role);
            company.Touch(); // mudança no contato = nova versão do cliente
            await _context.SaveChangesAsync();
            return Ok(ClientsController.ToDto(contact));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{contactId:guid}")]
    [Authorize(Roles = "Comercial,Admin")]
    public async Task<IActionResult> Delete(Guid clientId, Guid contactId)
    {
        var company = await _context.Companies.Include(x => x.Contacts).FirstOrDefaultAsync(x => x.Id == clientId);
        var contact = company?.Contacts.FirstOrDefault(x => x.Id == contactId);
        if (company == null || contact == null)
        {
            return NotFound(new { message = "Contato não encontrado" });
        }

        if (company.Contacts.Count == 1)
        {
            return BadRequest(new { message = "O cliente precisa de pelo menos um contato." });
        }

        company.Contacts.Remove(contact);
        _context.Contacts.Remove(contact);
        company.Touch(); // mudança no contato = nova versão do cliente
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
