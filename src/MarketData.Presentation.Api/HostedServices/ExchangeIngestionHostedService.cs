using MarketData.Application.Abstractions;
using MarketData.Application.Ingestion;

namespace MarketData.Presentation.Api.HostedServices;

public sealed class ExchangeIngestionHostedService(
    IEnumerable<IExchangeClient> clients,
    RawMessageChannel rawChannel,
    ILogger<ExchangeIngestionHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var exchangeClients = clients.ToArray();

        if (exchangeClients.Length == 0)
        {
            logger.LogWarning("No exchange clients are configured");
            return;
        }

        logger.LogInformation("Starting ingestion for {Count} exchange sources", exchangeClients.Length);
        var tasks = exchangeClients.Select(client => RunClientAsync(client, stoppingToken)).ToArray();
        await Task.WhenAll(tasks);
    }

    private async Task RunClientAsync(IExchangeClient client, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var raw in client.SubscribeAsync(cancellationToken))
            {
                await rawChannel.WriteAsync(raw, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ingestion loop for source {Source} crashed", client.Source);
        }
    }
}
