using System.Buffers;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using MarketData.Application.Abstractions;
using MarketData.Application.Options;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;
using Microsoft.Extensions.Logging;

namespace MarketData.Infrastructure.Exchanges;

public sealed class WebSocketExchangeClient(
    ExchangeSourceOptions options,
    ExchangeId source,
    IClock clock,
    ISourceStateStore sourceStateStore,
    IIngestionMetrics metrics,
    ILogger<WebSocketExchangeClient> logger) : IExchangeClient
{
    private readonly Uri _uri = new(options.WebSocketUrl, UriKind.Absolute);

    public ExchangeId Source { get; } = source;

    public async IAsyncEnumerable<RawExchangeMessage> SubscribeAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var attempt = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            using var socket = new ClientWebSocket();
            var connected = false;

            try
            {
                sourceStateStore.SetStatus(Source, ExchangeConnectionStatus.Connecting, _uri.ToString());
                logger.LogInformation("Connecting to exchange source {Source} at {Uri}", Source, _uri);

                await socket.ConnectAsync(_uri, cancellationToken);
                sourceStateStore.SetStatus(Source, ExchangeConnectionStatus.Connected);
                logger.LogInformation("Connected to exchange source {Source}", Source);

                if (attempt > 0)
                {
                    metrics.Reconnected(Source);
                }

                attempt = 0;
                connected = true;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                sourceStateStore.SetStatus(Source, ExchangeConnectionStatus.Stopped);
                yield break;
            }
            catch (Exception ex)
            {
                sourceStateStore.SetStatus(Source, ExchangeConnectionStatus.Degraded, ex.Message);
                logger.LogWarning(ex, "Exchange source {Source} failed", Source);
            }

            while (connected && socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                string? payload;

                try
                {
                    payload = await ReceiveTextMessageAsync(socket, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    sourceStateStore.SetStatus(Source, ExchangeConnectionStatus.Stopped);
                    yield break;
                }
                catch (Exception ex)
                {
                    sourceStateStore.SetStatus(Source, ExchangeConnectionStatus.Degraded, ex.Message);
                    logger.LogWarning(ex, "Exchange source {Source} receive loop failed", Source);
                    break;
                }

                if (payload is null)
                {
                    sourceStateStore.SetStatus(Source, ExchangeConnectionStatus.Disconnected, "remote close");
                    break;
                }

                yield return new RawExchangeMessage(Source, payload, clock.UtcNow);
            }

            var delay = ReconnectBackoff.NextDelay(attempt++);
            sourceStateStore.SetStatus(Source, ExchangeConnectionStatus.Reconnecting, $"next attempt in {delay}");
            logger.LogInformation("Reconnecting to exchange source {Source} in {Delay}", Source, delay);
            await Task.Delay(delay, cancellationToken);
        }
    }

    private static async Task<string?> ReceiveTextMessageAsync(
        ClientWebSocket socket,
        CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(16 * 1024);

        try
        {
            using var message = new MemoryStream();
            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(buffer, cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return null;
                }

                message.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            return result.MessageType == WebSocketMessageType.Text
                ? Encoding.UTF8.GetString(message.ToArray())
                : null;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
