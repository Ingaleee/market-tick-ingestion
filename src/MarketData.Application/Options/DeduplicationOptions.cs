namespace MarketData.Application.Options;

public sealed class DeduplicationOptions
{
    public TimeSpan Window { get; init; } = TimeSpan.FromSeconds(30);

    public int MaxEntries { get; init; } = 100_000;
}
