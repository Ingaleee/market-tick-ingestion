using MarketData.Application.State;
using MarketData.Domain.Exchanges;

namespace MarketData.Application.Abstractions;

public interface ISourceStateStore
{
    void SetStatus(ExchangeId source, ExchangeConnectionStatus status, string? reason = null);

    IReadOnlyCollection<SourceStateSnapshot> Snapshot();
}
