namespace MarketData.Application.State;

public sealed record IngestionStatsSnapshot(
    long RawReceived,
    long Normalized,
    long Duplicates,
    long Persisted,
    long Failed);
