using MarketData.Application.Abstractions;
using MarketData.Application.Options;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Ingestion;

public sealed class SlidingWindowTickDeduplicator(
    DeduplicationOptions options,
    IClock clock) : ITickDeduplicator
{
    private readonly Lock _gate = new();
    private readonly Dictionary<TickFingerprint, DateTimeOffset> _seen = [];
    private readonly Queue<(TickFingerprint Fingerprint, DateTimeOffset ExpiresAt)> _expirationQueue = [];

    public bool IsDuplicate(MarketTick tick)
    {
        var now = clock.UtcNow;
        var expiresAt = now.Add(options.Window);

        lock (_gate)
        {
            EvictExpired(now);
            var fingerprint = tick.Fingerprint;

            if (_seen.ContainsKey(fingerprint))
            {
                return true;
            }

            _seen[fingerprint] = expiresAt;
            _expirationQueue.Enqueue((fingerprint, expiresAt));

            if (_seen.Count > options.MaxEntries)
            {
                EvictOldest();
            }

            return false;
        }
    }

    private void EvictExpired(DateTimeOffset now)
    {
        while (_expirationQueue.Count > 0 && _expirationQueue.Peek().ExpiresAt <= now)
        {
            var item = _expirationQueue.Dequeue();
            if (_seen.TryGetValue(item.Fingerprint, out var currentExpiresAt) && currentExpiresAt <= now)
            {
                _seen.Remove(item.Fingerprint);
            }
        }
    }

    private void EvictOldest()
    {
        while (_seen.Count > options.MaxEntries && _expirationQueue.Count > 0)
        {
            var item = _expirationQueue.Dequeue();
            _seen.Remove(item.Fingerprint);
        }
    }
}
