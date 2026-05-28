namespace MarketData.Application.Options;

public sealed class ExchangeSourceOptions
{
    public string Source { get; init; } = string.Empty;

    public string WebSocketUrl { get; init; } = string.Empty;

    public bool Enabled { get; init; } = true;
}
