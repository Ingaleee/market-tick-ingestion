using MarketData.Application.Abstractions;
using MarketData.Application.Options;
using MarketData.Application.State;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Ingestion;

public sealed class BatchTickWriter(
    TickChannel channel,
    ITickRepository repository,
    BatchWriterOptions options,
    IngestionStatistics statistics,
    IIngestionMetrics metrics)
{
    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        await repository.InitializeAsync(cancellationToken);

        var batch = new List<MarketTick>(options.MaxBatchSize);
        using var timer = new PeriodicTimer(options.FlushInterval);

        var readerTask = ReadIntoBatchAsync(batch, cancellationToken);
        var timerTask = timer.WaitForNextTickAsync(cancellationToken).AsTask();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var completed = await Task.WhenAny(readerTask, timerTask);

                if (completed == readerTask)
                {
                    var hasMore = await readerTask;
                    if (batch.Count >= options.MaxBatchSize || !hasMore)
                    {
                        await FlushAsync(batch, cancellationToken);
                    }

                    if (!hasMore)
                    {
                        break;
                    }

                    readerTask = ReadIntoBatchAsync(batch, cancellationToken);
                }
                else
                {
                    await timerTask;
                    await FlushAsync(batch, cancellationToken);
                    timerTask = timer.WaitForNextTickAsync(cancellationToken).AsTask();
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            await FlushAsync(batch, CancellationToken.None);
        }
    }

    private async Task<bool> ReadIntoBatchAsync(List<MarketTick> batch, CancellationToken cancellationToken)
    {
        await foreach (var tick in channel.ReadAllAsync(cancellationToken))
        {
            batch.Add(tick);
            return true;
        }

        return false;
    }

    private async Task FlushAsync(List<MarketTick> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
        {
            return;
        }

        var ticks = batch.ToArray();
        batch.Clear();

        using var activity = IngestionDiagnostics.ActivitySource.StartActivity("tick.persist_batch");
        activity?.SetTag(ActivityNames.BatchSize, ticks.Length);
        var startedAt = TimeProvider.System.GetTimestamp();

        try
        {
            var result = await repository.SaveBatchAsync(ticks, cancellationToken);
            statistics.Persisted(result.Inserted);

            foreach (var (source, count) in result.InsertedBySource)
            {
                metrics.Persisted(source, count);
            }
        }
        finally
        {
            metrics.PersistenceLatency(ticks.Length, TimeProvider.System.GetElapsedTime(startedAt));
        }
    }
}
