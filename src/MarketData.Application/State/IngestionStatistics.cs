using System.Threading;

namespace MarketData.Application.State;

public sealed class IngestionStatistics
{
    private long _rawReceived;
    private long _normalized;
    private long _duplicates;
    private long _persisted;
    private long _failed;

    public void RawReceived() => Interlocked.Increment(ref _rawReceived);

    public void Normalized() => Interlocked.Increment(ref _normalized);

    public void Duplicate() => Interlocked.Increment(ref _duplicates);

    public void Persisted(int count) => Interlocked.Add(ref _persisted, count);

    public void Failed() => Interlocked.Increment(ref _failed);

    public IngestionStatsSnapshot Snapshot() => new(
        Interlocked.Read(ref _rawReceived),
        Interlocked.Read(ref _normalized),
        Interlocked.Read(ref _duplicates),
        Interlocked.Read(ref _persisted),
        Interlocked.Read(ref _failed));
}
