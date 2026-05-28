using MarketData.Domain.Exchanges;

namespace MarketData.Application.State;

public sealed record SourceStateSnapshot(
    ExchangeId Source,
    ExchangeConnectionStatus Status,
    string? Reason,
    DateTimeOffset UpdatedAt);
