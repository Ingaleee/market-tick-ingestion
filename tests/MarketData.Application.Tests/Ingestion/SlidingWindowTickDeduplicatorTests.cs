using MarketData.Application.Abstractions;
using MarketData.Application.Ingestion;
using MarketData.Application.Options;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Application.Tests.Ingestion;

public sealed class SlidingWindowTickDeduplicatorTests
{
    [Fact]
    public void IsDuplicate_returns_true_for_same_tick_inside_window()
    {
        var clock = new MutableClock(DateTimeOffset.Parse("2026-05-28T12:00:00Z"));
        var deduplicator = new SlidingWindowTickDeduplicator(
            new DeduplicationOptions { Window = TimeSpan.FromSeconds(30), MaxEntries = 100 },
            clock);
        var tick = CreateTick(clock.UtcNow);

        Assert.False(deduplicator.IsDuplicate(tick));
        Assert.True(deduplicator.IsDuplicate(tick));
    }

    [Fact]
    public void IsDuplicate_allows_same_tick_after_window_expires()
    {
        var clock = new MutableClock(DateTimeOffset.Parse("2026-05-28T12:00:00Z"));
        var deduplicator = new SlidingWindowTickDeduplicator(
            new DeduplicationOptions { Window = TimeSpan.FromSeconds(1), MaxEntries = 100 },
            clock);
        var tick = CreateTick(clock.UtcNow);

        Assert.False(deduplicator.IsDuplicate(tick));
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.False(deduplicator.IsDuplicate(tick));
    }

    private static MarketTick CreateTick(DateTimeOffset timestamp) => new(
        Guid.NewGuid(),
        new ExchangeId("binance-like"),
        new Ticker("BTC-USDT"),
        100m,
        1m,
        timestamp,
        timestamp,
        """{"symbol":"BTCUSDT"}""");

    private sealed class MutableClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; private set; } = utcNow;

        public void Advance(TimeSpan value) => UtcNow = UtcNow.Add(value);
    }
}
