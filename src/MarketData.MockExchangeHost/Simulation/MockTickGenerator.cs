using System.Globalization;
using System.Text.Json;

namespace MarketData.MockExchangeHost.Simulation;

public sealed class MockTickGenerator(MockExchangeFormat format)
{
    private static readonly string[] Symbols = ["BTC-USDT", "ETH-USDT", "SOL-USDT", "TON-USDT"];
    private decimal _basePrice = format switch
    {
        MockExchangeFormat.BinanceLike => 68_000m,
        MockExchangeFormat.KrakenLike => 3_800m,
        _ => 150m
    };

    public string NextPayload()
    {
        var symbol = Symbols[Random.Shared.Next(Symbols.Length)];
        _basePrice = Math.Max(1, _basePrice + Random.Shared.Next(-50, 51) / 10m);
        var volume = Math.Round((decimal)Random.Shared.NextDouble() * 3 + 0.01m, 6);
        var now = DateTimeOffset.UtcNow;

        return format switch
        {
            MockExchangeFormat.BinanceLike => JsonSerializer.Serialize(new
            {
                symbol = symbol.Replace("-", string.Empty, StringComparison.Ordinal),
                p = _basePrice.ToString(CultureInfo.InvariantCulture),
                q = volume.ToString(CultureInfo.InvariantCulture),
                T = now.ToUnixTimeMilliseconds()
            }),
            MockExchangeFormat.KrakenLike => JsonSerializer.Serialize(new object[]
            {
                "trade",
                new
                {
                    pair = symbol.Replace("-", "/", StringComparison.Ordinal),
                    price = _basePrice,
                    volume,
                    time = now
                }
            }),
            MockExchangeFormat.CoinbaseLike => JsonSerializer.Serialize(new
            {
                type = "ticker",
                product_id = symbol,
                price = _basePrice.ToString(CultureInfo.InvariantCulture),
                last_size = volume.ToString(CultureInfo.InvariantCulture),
                time = now
            }),
            _ => throw new InvalidOperationException("Unsupported mock exchange format.")
        };
    }
}
