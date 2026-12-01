namespace Services.Analytics;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

/// <summary>
/// Cache das consultas pesadas de analytics. Cada entrada expira em <see cref="Ttl"/> e todas são
/// descartadas quando uma proposta muda (<see cref="Invalidate"/>, chamado pelo ProposalNotifier).
/// </summary>
public class AnalyticsCache
{
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;
    private CancellationTokenSource _reset = new();

    public AnalyticsCache(IMemoryCache cache)
    {
        _cache = cache;
    }

    public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory)
    {
        if (_cache.TryGetValue(key, out T? cached) && cached is not null)
        {
            return cached;
        }

        var token = Volatile.Read(ref _reset).Token;
        var value = await factory();
        _cache.Set(key, value, new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(Ttl)
            .AddExpirationToken(new CancellationChangeToken(token)));
        return value;
    }

    public void Invalidate()
    {
        var previous = Interlocked.Exchange(ref _reset, new CancellationTokenSource());
        previous.Cancel();
        previous.Dispose();
    }
}
