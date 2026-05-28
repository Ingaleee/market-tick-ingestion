using MarketData.Domain.Exchanges;

namespace MarketData.Application.Abstractions;

public sealed record TickPersistenceResult(
    int Attempted,
    int Inserted,
    IReadOnlyDictionary<ExchangeId, int> InsertedBySource)
{
    public int DuplicatesSkipped => Attempted - Inserted;

    public static TickPersistenceResult Empty { get; } =
        new(0, 0, new Dictionary<ExchangeId, int>());
}
