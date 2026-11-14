namespace Services;

using Data;
using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;
using MySqlConnector;
using Utils;

public sealed class ProposalLockedException(ProposalEditLockModel? holder, string message) : Exception(message)
{
    public ProposalEditLockModel? Holder { get; } = holder;
}

public class ProposalEditLocks
{
    private const int MySqlDuplicateKey = 1062;
    private readonly AppDbContext _context;
    private readonly ProposalNotifier _notifier;

    public ProposalEditLocks(AppDbContext context, ProposalNotifier notifier, IConfiguration configuration)
    {
        _context = context;
        _notifier = notifier;
        Lease = TimeSpan.FromSeconds(Math.Max(5, configuration.GetValue("ProposalLocks:LeaseSeconds", 120)));
    }

    public TimeSpan Lease { get; }

    public async Task<ProposalEditLockModel?> GetActiveAsync(string code)
    {
        var now = DateTime.UtcNow;
        return await _context.ProposalEditLocks.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Code == code && l.ExpiresAt > now);
    }

    public async Task<Dictionary<string, ProposalEditLockModel>> GetActiveAsync(IEnumerable<string> codes)
    {
        var list = codes.Distinct().ToList();
        var now = DateTime.UtcNow;
        return await _context.ProposalEditLocks.AsNoTracking()
            .Where(l => list.Contains(l.Code) && l.ExpiresAt > now)
            .ToDictionaryAsync(l => l.Code);
    }

    public async Task<ProposalEditLockModel> AcquireAsync(ProposalModel proposal, Guid userId, string userName, bool force)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.Add(Lease);

        var current = await GetActiveAsync(proposal.Code);
        if (current != null && current.UserId != userId && !force)
        {
            throw Locked(current);
        }

        var renewed = await _context.ProposalEditLocks
            .Where(l => l.Code == proposal.Code && (force || l.UserId == userId || l.ExpiresAt <= now))
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.AcquiredAt, l => l.UserId == userId && l.ExpiresAt > now ? l.AcquiredAt : now)
                .SetProperty(l => l.ProposalId, proposal.Id)
                .SetProperty(l => l.UserId, userId)
                .SetProperty(l => l.UserName, userName)
                .SetProperty(l => l.ExpiresAt, expiresAt));

        if (renewed == 0)
        {
            var created = new ProposalEditLockModel(proposal.Code, proposal.Id, userId, userName, now, expiresAt);
            _context.ProposalEditLocks.Add(created);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: MySqlDuplicateKey })
            {
                _context.Entry(created).State = EntityState.Detached;
                throw Locked(await GetActiveAsync(proposal.Code));
            }
        }

        var acquired = await GetActiveAsync(proposal.Code) ?? throw Locked(null);
        if (acquired.UserId != userId)
        {
            throw Locked(acquired);
        }

        if (current?.UserId != userId)
        {
            await _notifier.NotifyLockAsync(proposal.Code, proposal.Id, acquired);
        }

        return acquired;
    }

    public async Task ReleaseAsync(ProposalModel proposal, Guid userId)
    {
        var removed = await _context.ProposalEditLocks
            .Where(l => l.Code == proposal.Code && l.UserId == userId)
            .ExecuteDeleteAsync();
        if (removed > 0)
        {
            await _notifier.NotifyLockAsync(proposal.Code, proposal.Id, null);
        }
    }

    public async Task RemoveAsync(string code) =>
        await _context.ProposalEditLocks.Where(l => l.Code == code).ExecuteDeleteAsync();

    public async Task EnsureNotLockedByOtherAsync(string code, Guid? userId)
    {
        var current = await GetActiveAsync(code);
        if (current != null && current.UserId != userId)
        {
            throw Locked(current);
        }
    }

    public async Task EnsureHeldByAsync(string code, Guid? userId)
    {
        var current = await GetActiveAsync(code);
        if (current == null)
        {
            throw new ProposalLockedException(null, "A edição desta proposta expirou. Abra a edição novamente para salvar.");
        }

        if (current.UserId != userId)
        {
            throw Locked(current);
        }
    }

    public ProposalEditLockDto ToDto(ProposalEditLockModel model, Guid? viewerId) => new()
    {
        ProposalId = model.ProposalId,
        Code = model.Code,
        UserId = model.UserId,
        UserName = model.UserName,
        AcquiredAt = model.AcquiredAt,
        ExpiresAt = model.ExpiresAt,
        LeaseSeconds = (int)Lease.TotalSeconds,
        IsMine = model.UserId == viewerId
    };

    private static ProposalLockedException Locked(ProposalEditLockModel? holder) =>
        new(holder, holder == null
            ? "Outra pessoa começou a editar esta proposta. Tente novamente em instantes."
            : $"{holder.UserName} está editando esta proposta desde {BrazilTime.ToLocal(holder.AcquiredAt):HH:mm}.");
}
