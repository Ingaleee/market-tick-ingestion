using MarketData.Application.Ingestion;

namespace MarketData.Presentation.Api.HostedServices;

public sealed class TickPersistenceHostedService(
    BatchTickWriter writer,
    ILogger<TickPersistenceHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Starting tick batch persistence worker");
        await writer.ExecuteAsync(stoppingToken);
    }
}
