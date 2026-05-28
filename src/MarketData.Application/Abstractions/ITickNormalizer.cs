using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Abstractions;

public interface ITickNormalizer
{
    ExchangeId Source { get; }

    ValueTask<MarketTick> NormalizeAsync(RawExchangeMessage message, CancellationToken cancellationToken);
}
