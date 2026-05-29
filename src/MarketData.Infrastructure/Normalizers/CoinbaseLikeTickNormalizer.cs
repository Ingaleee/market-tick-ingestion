using System.Text.Json;
using MarketData.Application.Abstractions;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Infrastructure.Normalizers;

public sealed class CoinbaseLikeTickNormalizer : ITickNormalizer
{
    public ExchangeId Source { get; } = new("coinbase-like");

    public ValueTask<MarketTick> NormalizeAsync(RawExchangeMessage message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var document = JsonDocument.Parse(message.Payload);
        var root = document.RootElement;

        var tick = new MarketTick(
            Guid.NewGuid(),
            Source,
            new Ticker(root.RequiredString("product_id")),
            root.RequiredDecimal("price"),
            root.RequiredDecimal("last_size"),
            root.RequiredTimestamp("time"),
            message.ReceivedAt,
            message.Payload);

        return ValueTask.FromResult(tick);
    }
}
