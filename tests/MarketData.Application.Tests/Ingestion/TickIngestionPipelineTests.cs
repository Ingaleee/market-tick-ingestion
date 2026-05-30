using MarketData.Application.Abstractions;
using MarketData.Application.Ingestion;
using MarketData.Application.Options;
using MarketData.Application.State;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Tests.Ingestion;

public sealed class TickIngestionPipelineTests
{
    [Fact]
    public async Task ProcessAsync_accepts_first_tick_and_marks_second_as_duplicate()
    {
        var source = new ExchangeId("binance-like");
        var clock = new FixedClock(DateTimeOffset.Parse("2026-05-28T12:00:00Z"));
        var tick = new MarketTick(
            Guid.NewGuid(),
            source,
            new Ticker("BTC-USDT"),
            100m,
            1m,
            clock.UtcNow,
            clock.UtcNow,
            """{"symbol":"BTCUSDT"}""");

        var pipeline = new TickIngestionPipeline(
            new FakeRegistry(new FakeNormalizer(source, tick)),
            new SlidingWindowTickDeduplicator(new DeduplicationOptions(), clock),
            new TickChannel(10),
            new IngestionStatistics(),
            new NoopMetrics());

        var raw = new RawExchangeMessage(source, tick.RawPayload, clock.UtcNow);

        var first = await pipeline.ProcessAsync(raw, CancellationToken.None);
        var second = await pipeline.ProcessAsync(raw, CancellationToken.None);

        Assert.Equal(TickProcessingStatus.Accepted, first.Status);
        Assert.Equal(TickProcessingStatus.Duplicate, second.Status);
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class FakeRegistry(ITickNormalizer normalizer) : ITickNormalizerRegistry
    {
        public ITickNormalizer GetRequired(ExchangeId source) => normalizer;
    }

    private sealed class FakeNormalizer(ExchangeId source, MarketTick tick) : ITickNormalizer
    {
        public ExchangeId Source { get; } = source;

        public ValueTask<MarketTick> NormalizeAsync(RawExchangeMessage message, CancellationToken cancellationToken)
            => ValueTask.FromResult(tick);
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
