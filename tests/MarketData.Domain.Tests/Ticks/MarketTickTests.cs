using MarketData.Domain.Common;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;

namespace MarketData.Domain.Tests.Ticks;

public sealed class MarketTickTests
{
    [Fact]
    public void Constructor_normalizes_ticker_and_source()
    {
        var tick = new MarketTick(
            Guid.NewGuid(),
            new ExchangeId(" Binance-Like "),
            new Ticker("btc/usdt"),
            10m,
            0.5m,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            "{}");

        Assert.Equal("binance-like", tick.Source.Value);
        Assert.Equal("BTC-USDT", tick.Ticker.Value);
    }

    [Fact]
    public void Constructor_rejects_non_positive_price()
    {
        var exception = Assert.Throws<DomainException>(() => new MarketTick(
            Guid.NewGuid(),
            new ExchangeId("binance-like"),
            new Ticker("BTC-USDT"),
            0m,
            0.5m,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            "{}"));

        Assert.Contains("price", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
