using MarketData.Domain.Exchanges;

namespace MarketData.Domain.Ticks;

public readonly record struct TickFingerprint(
    ExchangeId Source,
    Ticker Ticker,
    decimal Price,
    decimal Volume,
    DateTimeOffset ExchangeTimestamp);
