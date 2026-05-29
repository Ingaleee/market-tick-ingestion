using MarketData.Domain.Ticks;

namespace MarketData.Application.Ingestion;

public sealed class RawMessageChannel(int capacity)
{
    private readonly BoundedWorkQueue<RawExchangeMessage> _queue = new(capacity);

    public int Depth => _queue.Depth;

    public ValueTask WriteAsync(RawExchangeMessage message, CancellationToken cancellationToken)
        => _queue.WriteAsync(message, cancellationToken);

    public IAsyncEnumerable<RawExchangeMessage> ReadAllAsync(CancellationToken cancellationToken)
        => _queue.ReadAllAsync(cancellationToken);

    public void Complete(Exception? error = null) => _queue.Complete(error);
}
