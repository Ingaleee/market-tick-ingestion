using MarketData.Application.Abstractions;
using MarketData.Application.Ingestion;
using MarketData.Application.Options;
using MarketData.Application.State;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Tests.Ingestion;

public sealed class BatchTickWriterTests
{
    [Fact]
    public async Task ExecuteAsync_counts_only_rows_inserted_by_repository()
    {
        var source = new ExchangeId("binance-like");
        var channel = new TickChannel(10);
        await channel.WriteAsync(CreateTick(source, 1), CancellationToken.None);
        await channel.WriteAsync(CreateTick(source, 2), CancellationToken.None);
        channel.Complete();

        var statistics = new IngestionStatistics();
        var repository = new FakeRepository(new TickPersistenceResult(
            2,
            1,
            new Dictionary<ExchangeId, int> { [source] = 1 }));
        var writer = new BatchTickWriter(
            channel,
            repository,
            new BatchWriterOptions { MaxBatchSize = 10, FlushInterval = TimeSpan.FromSeconds(10) },
            statistics,
            new NoopMetrics());

        await writer.ExecuteAsync(CancellationToken.None);

        Assert.Equal(1, statistics.Snapshot().Persisted);
    }

    private static MarketTick CreateTick(ExchangeId source, int sequence) => new(
        Guid.NewGuid(),
        source,
        new Ticker("BTC-USDT"),
        100m + sequence,
        1m,
        DateTimeOffset.Parse("2026-05-28T12:00:00Z").AddTicks(sequence),
        DateTimeOffset.Parse("2026-05-28T12:00:00Z"),
        """{"symbol":"BTCUSDT"}""");

    private sealed class FakeRepository(TickPersistenceResult result) : ITickRepository
    {
        public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<TickPersistenceResult> SaveBatchAsync(
            IReadOnlyCollection<MarketTick> ticks,
            CancellationToken cancellationToken)
            => Task.FromResult(result);

        public Task<IReadOnlyCollection<MarketTick>> GetRecentAsync(int take, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyCollection<MarketTick>>(Array.Empty<MarketTick>());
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
