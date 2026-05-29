using System.Text.Json;
using MarketData.Application.Abstractions;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Infrastructure.Normalizers;

public sealed class KrakenLikeTickNormalizer : ITickNormalizer
{
    public ExchangeId Source { get; } = new("kraken-like");

    public ValueTask<MarketTick> NormalizeAsync(RawExchangeMessage message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var document = JsonDocument.Parse(message.Payload);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() < 2)
        {
            throw new FormatException("Kraken-like message must be an array with payload at index 1.");
        }

        var payload = root[1];
        var tick = new MarketTick(
            Guid.NewGuid(),
            Source,
            new Ticker(payload.RequiredString("pair")),
            payload.RequiredDecimal("price"),
            payload.RequiredDecimal("volume"),
            payload.RequiredTimestamp("time"),
            message.ReceivedAt,
            message.Payload);

        return ValueTask.FromResult(tick);
    }
}
