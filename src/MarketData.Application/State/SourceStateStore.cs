using System.Collections.Concurrent;
using MarketData.Application.Abstractions;
using MarketData.Domain.Exchanges;

namespace MarketData.Application.State;

public sealed class SourceStateStore(IClock clock) : ISourceStateStore
{
    private readonly ConcurrentDictionary<ExchangeId, SourceStateSnapshot> _states = new();

    public void SetStatus(ExchangeId source, ExchangeConnectionStatus status, string? reason = null)
    {
        _states[source] = new SourceStateSnapshot(source, status, reason, clock.UtcNow);
    }

    public IReadOnlyCollection<SourceStateSnapshot> Snapshot()
        => _states.Values.OrderBy(static state => state.Source.Value).ToArray();
}
