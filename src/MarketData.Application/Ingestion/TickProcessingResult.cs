using MarketData.Domain.Ticks;

namespace MarketData.Application.Ingestion;

public sealed record TickProcessingResult(
    TickProcessingStatus Status,
    MarketTick? Tick = null,
    string? Error = null)
{
    public static TickProcessingResult Accepted(MarketTick tick) => new(TickProcessingStatus.Accepted, tick);

    public static TickProcessingResult Duplicate(MarketTick tick) => new(TickProcessingStatus.Duplicate, tick);

    public static TickProcessingResult Failed(string error) => new(TickProcessingStatus.Failed, Error: error);
}
