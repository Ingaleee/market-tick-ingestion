using MarketData.Domain.Ticks;

namespace MarketData.Application.Abstractions;

public interface ITickRepository
{
    Task InitializeAsync(CancellationToken cancellationToken);

    Task<TickPersistenceResult> SaveBatchAsync(IReadOnlyCollection<MarketTick> ticks, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MarketTick>> GetRecentAsync(int take, CancellationToken cancellationToken);
}
