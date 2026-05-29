using System.Threading.Channels;

namespace MarketData.Application.Ingestion;

public sealed class BoundedWorkQueue<T>
{
    private readonly Channel<T> _channel;
    private int _depth;

    public BoundedWorkQueue(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Queue capacity must be positive.");
        }

        _channel = Channel.CreateBounded<T>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    }

    public int Depth => Volatile.Read(ref _depth);

    public async ValueTask WriteAsync(T item, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _depth);

        try
        {
            await _channel.Writer.WriteAsync(item, cancellationToken);
        }
        catch
        {
            Interlocked.Decrement(ref _depth);
            throw;
        }
    }

    public async IAsyncEnumerable<T> ReadAllAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            Interlocked.Decrement(ref _depth);
            yield return item;
        }
    }

    public void Complete(Exception? error = null) => _channel.Writer.TryComplete(error);
}
