using System.Collections.Concurrent;
using MarketData.Application.Abstractions;
using MarketData.Application.Ingestion;
using MarketData.Application.Options;
using MarketData.Application.State;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Tests.Ingestion;

public sealed class TickIngestionConcurrencyTests
{
    [Fact]
    public async Task Pipeline_accepts_many_unique_messages_from_parallel_workers()
    {
        const int messageCount = 1_000;
        var source = new ExchangeId("binance-like");
        var clock = new FixedClock(DateTimeOffset.Parse("2026-05-28T12:00:00Z"));
        var statistics = new IngestionStatistics();
        var pipeline = new TickIngestionPipeline(
            new FakeRegistry(new SequenceNormalizer(source, clock)),
            new SlidingWindowTickDeduplicator(
                new DeduplicationOptions { Window = TimeSpan.FromSeconds(30), MaxEntries = 10_000 },
                clock),
            new TickChannel(messageCount),
            statistics,
            new NoopMetrics());

        var results = new ConcurrentBag<TickProcessingResult>();
        var messages = Enumerable.Range(0, messageCount)
            .Select(index => new RawExchangeMessage(source, index.ToString(), clock.UtcNow))
            .ToArray();

        await Parallel.ForEachAsync(
            messages,
            new ParallelOptions { MaxDegreeOfParallelism = 16 },
            async (raw, cancellationToken) =>
            {
                results.Add(await pipeline.ProcessAsync(raw, cancellationToken));
            });

        Assert.Equal(messageCount, results.Count(static result => result.Status == TickProcessingStatus.Accepted));
        Assert.Equal(messageCount, statistics.Snapshot().Normalized);
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class FakeRegistry(ITickNormalizer normalizer) : ITickNormalizerRegistry
    {
        public ITickNormalizer GetRequired(ExchangeId source) => normalizer;
    }

    private sealed class SequenceNormalizer(ExchangeId source, IClock clock) : ITickNormalizer
    {
        public ExchangeId Source { get; } = source;

        public ValueTask<MarketTick> NormalizeAsync(RawExchangeMessage message, CancellationToken cancellationToken)
        {
            var sequence = int.Parse(message.Payload, System.Globalization.CultureInfo.InvariantCulture);
            var tick = new MarketTick(
                Guid.NewGuid(),
                Source,
                new Ticker("BTC-USDT"),
                100m + sequence,
                1m,
                clock.UtcNow.AddTicks(sequence),
                message.ReceivedAt,
                message.Payload);

            return ValueTask.FromResult(tick);
        }
    }

    private sealed class NoopMetrics : IIngestionMetrics
    {
        public void RawReceived(ExchangeId source)
        {
        }

        public void Normalized(ExchangeId source)
        {
        }

        public void Duplicate(ExchangeId source)
        {
        }

        public void Persisted(ExchangeId source, int count)
        {
        }

        public void Failed(ExchangeId source, string stage)
        {
        }

        public void Reconnected(ExchangeId source)
        {
        }

        public void ProcessingLatency(ExchangeId source, TimeSpan elapsed)
        {
        }

        public void PersistenceLatency(int batchSize, TimeSpan elapsed)
        {
        }
    }
}
