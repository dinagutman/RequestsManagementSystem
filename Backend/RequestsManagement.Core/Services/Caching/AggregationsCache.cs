using Microsoft.Extensions.Caching.Memory;
using RequestsManagement.Core.Common.DTO;

namespace RequestsManagement.Core.Services.Caching;

/// <summary>
/// In-memory cache for the dashboard aggregations (registered as Singleton).
///
/// Why this data: the aggregations scan the whole table (GROUP BY over 100K rows), every user
/// loads them on every visit, and a few seconds of staleness is acceptable - unlike the list itself.
///
/// Expiration: absolute, <see cref="Expiration"/>. Invalidation: <see cref="Invalidate"/> is called
/// after every successful status change (single or bulk).
///
/// A version counter prevents a race where a read that started before an update finishes after
/// the invalidation and writes the old numbers back into the cache.
/// </summary>
public sealed class AggregationsCache
{
    public static readonly TimeSpan Expiration = TimeSpan.FromSeconds(60);
    private const string Key = "requests:aggregations";

    private readonly IMemoryCache _cache;
    private long _version;

    public AggregationsCache(IMemoryCache cache)
    {
        _cache = cache;
    }

    public async Task<AggregationDto> GetOrCreateAsync(Func<Task<AggregationDto>> factory)
    {
        if (_cache.TryGetValue(Key, out AggregationDto? cached) && cached is not null)
            return cached;

        long versionBefore = Interlocked.Read(ref _version);
        AggregationDto fresh = await factory();

        // Only store the value if no update happened while it was being computed.
        if (Interlocked.Read(ref _version) == versionBefore)
            _cache.Set(Key, fresh, Expiration);

        return fresh;
    }

    public void Invalidate()
    {
        Interlocked.Increment(ref _version);
        _cache.Remove(Key);
    }
}
