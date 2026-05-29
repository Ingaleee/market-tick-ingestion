using System.Text.Json;
using MarketData.Application.Abstractions;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Infrastructure.Normalizers;

public sealed class BinanceLikeTickNormalizer : ITickNormalizer
{
    public ExchangeId Source { get; } = new("binance-like");

    public ValueTask<MarketTick> NormalizeAsync(RawExchangeMessage message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var document = JsonDocument.Parse(message.Payload);
        var root = document.RootElement;

        var tick = new MarketTick(
            Guid.NewGuid(),
            Source,
            new Ticker(root.RequiredString("symbol")),
            root.RequiredDecimal("p"),
            root.RequiredDecimal("q"),
            root.RequiredUnixMilliseconds("T"),
            message.ReceivedAt,
            message.Payload);

        return ValueTask.FromResult(tick);
    }
}
