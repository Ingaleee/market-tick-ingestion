using MarketData.Application.State;
using MarketData.Application.Ingestion;

namespace MarketData.Presentation.Api.HostedServices;

public sealed class MetricsReporterHostedService(
    IngestionStatistics statistics,
    RawMessageChannel rawChannel,
    TickChannel tickChannel,
    ILogger<MetricsReporterHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var snapshot = statistics.Snapshot();
            logger.LogInformation(
                "Ingestion counters: raw={RawReceived}, normalized={Normalized}, duplicates={Duplicates}, persisted={Persisted}, failed={Failed}, rawQueueDepth={RawDepth}, tickQueueDepth={TickDepth}",
                snapshot.RawReceived,
                snapshot.Normalized,
                snapshot.Duplicates,
                snapshot.Persisted,
                snapshot.Failed,
                rawChannel.Depth,
                tickChannel.Depth);
        }
    }
}
