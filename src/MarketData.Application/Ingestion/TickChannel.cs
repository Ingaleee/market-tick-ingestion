using MarketData.Domain.Ticks;

namespace MarketData.Application.Ingestion;

public sealed class TickChannel(int capacity)
{
    private readonly BoundedWorkQueue<MarketTick> _queue = new(capacity);

    public int Depth => _queue.Depth;

    public ValueTask WriteAsync(MarketTick tick, CancellationToken cancellationToken)
        => _queue.WriteAsync(tick, cancellationToken);

    public IAsyncEnumerable<MarketTick> ReadAllAsync(CancellationToken cancellationToken)
        => _queue.ReadAllAsync(cancellationToken);

    public void Complete(Exception? error = null) => _queue.Complete(error);
}
