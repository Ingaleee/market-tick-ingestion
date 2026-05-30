using System.Net.WebSockets;
using System.Text;
using MarketData.MockExchangeHost.Simulation;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(15)
});

app.MapGet("/", () => Results.Ok(new
{
    service = "Mock exchange host",
    sockets = new[] { "/ws/binance", "/ws/kraken", "/ws/coinbase" }
}));

app.Map("/ws/binance", context => StreamExchangeAsync(context, MockExchangeFormat.BinanceLike));
app.Map("/ws/kraken", context => StreamExchangeAsync(context, MockExchangeFormat.KrakenLike));
app.Map("/ws/coinbase", context => StreamExchangeAsync(context, MockExchangeFormat.CoinbaseLike));

app.Run();

static async Task StreamExchangeAsync(HttpContext context, MockExchangeFormat format)
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    var generator = new MockTickGenerator(format);
    string? previous = null;

    while (!context.RequestAborted.IsCancellationRequested && socket.State == WebSocketState.Open)
    {
        var payload = Random.Shared.NextDouble() < 0.05 && previous is not null
            ? previous
            : generator.NextPayload();

        previous = payload;
        var bytes = Encoding.UTF8.GetBytes(payload);
        await socket.SendAsync(bytes, WebSocketMessageType.Text, true, context.RequestAborted);

        if (Random.Shared.NextDouble() < 0.01)
        {
            await socket.CloseAsync(
                WebSocketCloseStatus.EndpointUnavailable,
                "simulated exchange disconnect",
                context.RequestAborted);
            break;
        }

        await Task.Delay(Random.Shared.Next(25, 70), context.RequestAborted);
    }
}
