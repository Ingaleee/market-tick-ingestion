using MarketData.Application.Abstractions;
using MarketData.Application.State;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Ingestion;

public sealed class TickIngestionPipeline(
    ITickNormalizerRegistry normalizers,
    ITickDeduplicator deduplicator,
    TickChannel channel,
    IngestionStatistics statistics,
    IIngestionMetrics metrics)
{
    public async ValueTask<TickProcessingResult> ProcessAsync(
        RawExchangeMessage raw,
        CancellationToken cancellationToken)
    {
        statistics.RawReceived();
        metrics.RawReceived(raw.Source);
        using var activity = IngestionDiagnostics.ActivitySource.StartActivity("tick.process");
        activity?.SetTag(ActivityNames.Source, raw.Source.Value);
        var startedAt = TimeProvider.System.GetTimestamp();

        try
        {
            var tick = await normalizers.GetRequired(raw.Source).NormalizeAsync(raw, cancellationToken);
            statistics.Normalized();
            metrics.Normalized(raw.Source);
            activity?.SetTag(ActivityNames.Ticker, tick.Ticker.Value);

            if (deduplicator.IsDuplicate(tick))
            {
                statistics.Duplicate();
                metrics.Duplicate(raw.Source);
                activity?.SetTag(ActivityNames.ProcessingStatus, "duplicate");
                return TickProcessingResult.Duplicate(tick);
            }

            await channel.WriteAsync(tick, cancellationToken);
            activity?.SetTag(ActivityNames.ProcessingStatus, "accepted");
            return TickProcessingResult.Accepted(tick);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            statistics.Failed();
            metrics.Failed(raw.Source, "normalize-or-enqueue");
            activity?.SetTag(ActivityNames.ProcessingStatus, "failed");
            activity?.SetTag(ActivityNames.ErrorType, ex.GetType().Name);
            return TickProcessingResult.Failed(ex.Message);
        }
        finally
        {
            metrics.ProcessingLatency(raw.Source, TimeProvider.System.GetElapsedTime(startedAt));
        }
    }
}
