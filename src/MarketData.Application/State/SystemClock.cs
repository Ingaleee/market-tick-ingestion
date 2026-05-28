using MarketData.Application.Abstractions;

namespace MarketData.Application.State;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
