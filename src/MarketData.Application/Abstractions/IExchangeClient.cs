using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Abstractions;

public interface IExchangeClient
{
    ExchangeId Source { get; }

    IAsyncEnumerable<RawExchangeMessage> SubscribeAsync(CancellationToken cancellationToken);
}
