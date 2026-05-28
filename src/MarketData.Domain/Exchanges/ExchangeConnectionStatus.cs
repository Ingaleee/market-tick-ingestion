namespace MarketData.Domain.Exchanges;

public enum ExchangeConnectionStatus
{
    Unknown = 0,
    Connecting = 1,
    Connected = 2,
    Reconnecting = 3,
    Disconnected = 4,
    Degraded = 5,
    Stopped = 6
}
