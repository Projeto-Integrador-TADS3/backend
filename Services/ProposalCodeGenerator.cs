namespace Services;

using Data;
using Microsoft.EntityFrameworkCore;
using Models;

public class ProposalCodeGenerator
{
    private readonly AppDbContext _context;

    public ProposalCodeGenerator(AppDbContext context)
    {
        _context = context;
    }

    public async Task<string> GenerateAsync(int year, CancellationToken cancellationToken = default)
    {
        // The row is locked by the surrounding transaction. The upsert also makes
        // the first proposal of a year safe when two requests arrive together.
        await _context.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO ProposalSequences (Year, LastSequence, Version)
            VALUES ({year}, 0, 0)
            ON DUPLICATE KEY UPDATE Year = VALUES(Year);", cancellationToken);

        var sequence = await _context.ProposalSequences
            .FromSqlInterpolated($"SELECT * FROM ProposalSequences WHERE Year = {year} FOR UPDATE")
            .SingleAsync(cancellationToken);

        var number = sequence.Advance();
        await _context.SaveChangesAsync(cancellationToken);
        return $"v{year}-{number:D4}-serv-crv";
    }
}
