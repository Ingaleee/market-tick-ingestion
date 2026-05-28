using MarketData.Domain.Common;
using MarketData.Domain.Exchanges;

namespace MarketData.Domain.Ticks;

public sealed record RawExchangeMessage
{
    public RawExchangeMessage(ExchangeId source, string payload, DateTimeOffset receivedAt)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new DomainException("Raw payload cannot be empty.");
        }

        if (receivedAt == default)
        {
            throw new DomainException("Received timestamp must be specified.");
        }

        Source = source;
        Payload = payload;
        ReceivedAt = receivedAt;
    }

    public ExchangeId Source { get; }

    public string Payload { get; }

    public DateTimeOffset ReceivedAt { get; }
}
