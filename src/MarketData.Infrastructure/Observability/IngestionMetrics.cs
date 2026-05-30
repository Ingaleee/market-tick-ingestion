using System.Diagnostics.Metrics;
using MarketData.Application.Abstractions;
using MarketData.Domain.Exchanges;

namespace MarketData.Infrastructure.Observability;

public sealed class IngestionMetrics : IIngestionMetrics, IDisposable
{
    public const string MeterName = "MarketData.Ingestion";

    private readonly Meter _meter = new(MeterName, "1.0.0");
    private readonly Counter<long> _rawReceived;
    private readonly Counter<long> _normalized;
    private readonly Counter<long> _duplicates;
    private readonly Counter<long> _persisted;
    private readonly Counter<long> _failed;
    private readonly Counter<long> _reconnected;
    private readonly Histogram<double> _processingLatency;
    private readonly Histogram<double> _persistenceLatency;

    public IngestionMetrics()
    {
        _rawReceived = _meter.CreateCounter<long>("marketdata_ticks_raw_received_total");
        _normalized = _meter.CreateCounter<long>("marketdata_ticks_normalized_total");
        _duplicates = _meter.CreateCounter<long>("marketdata_ticks_duplicate_total");
        _persisted = _meter.CreateCounter<long>("marketdata_ticks_persisted_total");
        _failed = _meter.CreateCounter<long>("marketdata_ticks_failed_total");
        _reconnected = _meter.CreateCounter<long>("marketdata_source_reconnect_total");
        _processingLatency = _meter.CreateHistogram<double>("marketdata_tick_processing_duration_ms");
        _persistenceLatency = _meter.CreateHistogram<double>("marketdata_batch_persistence_duration_ms");
    }

    public void RawReceived(ExchangeId source) => _rawReceived.Add(1, SourceTag(source));

    public void Normalized(ExchangeId source) => _normalized.Add(1, SourceTag(source));

    public void Duplicate(ExchangeId source) => _duplicates.Add(1, SourceTag(source));

    public void Persisted(ExchangeId source, int count) => _persisted.Add(count, SourceTag(source));

    public void Failed(ExchangeId source, string stage)
        => _failed.Add(1, SourceTag(source), new KeyValuePair<string, object?>("stage", stage));

    public void Reconnected(ExchangeId source) => _reconnected.Add(1, SourceTag(source));

    public void ProcessingLatency(ExchangeId source, TimeSpan elapsed)
        => _processingLatency.Record(elapsed.TotalMilliseconds, SourceTag(source));

    public void PersistenceLatency(int batchSize, TimeSpan elapsed)
        => _persistenceLatency.Record(
            elapsed.TotalMilliseconds,
            new KeyValuePair<string, object?>("batch_size", batchSize));

    public void Dispose() => _meter.Dispose();

    private static KeyValuePair<string, object?> SourceTag(ExchangeId source)
        => new("source", source.Value);
}
