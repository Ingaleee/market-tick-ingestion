namespace MarketData.Application.Options;

public sealed class BatchWriterOptions
{
    public int MaxBatchSize { get; init; } = 100;

    public TimeSpan FlushInterval { get; init; } = TimeSpan.FromMilliseconds(500);
}
