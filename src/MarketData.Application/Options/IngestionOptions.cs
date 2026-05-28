namespace MarketData.Application.Options;

public sealed class IngestionOptions
{
    public int RawChannelCapacity { get; init; } = 10_000;

    public int TickChannelCapacity { get; init; } = 5_000;

    public int ProcessingWorkers { get; init; } = Math.Max(2, Environment.ProcessorCount / 2);

    public IReadOnlyCollection<ExchangeSourceOptions> Sources { get; init; } = Array.Empty<ExchangeSourceOptions>();
}
