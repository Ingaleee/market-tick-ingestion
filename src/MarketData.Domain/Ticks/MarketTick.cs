using MarketData.Domain.Common;
using MarketData.Domain.Exchanges;

namespace MarketData.Domain.Ticks;

public sealed record MarketTick
{
    public MarketTick(
        Guid id,
        ExchangeId source,
        Ticker ticker,
        decimal price,
        decimal volume,
        DateTimeOffset exchangeTimestamp,
        DateTimeOffset receivedAt,
        string rawPayload)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Tick id cannot be empty.");
        }

        if (price <= 0)
        {
            throw new DomainException("Tick price must be positive.");
        }

        if (volume <= 0)
        {
            throw new DomainException("Tick volume must be positive.");
        }

        if (exchangeTimestamp == default)
        {
            throw new DomainException("Exchange timestamp must be specified.");
        }

        if (receivedAt == default)
        {
            throw new DomainException("Received timestamp must be specified.");
        }

        if (string.IsNullOrWhiteSpace(rawPayload))
        {
            throw new DomainException("Raw payload cannot be empty.");
        }

        Id = id;
        Source = source;
        Ticker = ticker;
        Price = price;
        Volume = volume;
        ExchangeTimestamp = exchangeTimestamp;
        ReceivedAt = receivedAt;
        RawPayload = rawPayload;
    }

    public Guid Id { get; }

    public ExchangeId Source { get; }

    public Ticker Ticker { get; }

    public decimal Price { get; }

    public decimal Volume { get; }

    public DateTimeOffset ExchangeTimestamp { get; }

    public DateTimeOffset ReceivedAt { get; }

    public string RawPayload { get; }

    public TickFingerprint Fingerprint => new(Source, Ticker, Price, Volume, ExchangeTimestamp);
}
