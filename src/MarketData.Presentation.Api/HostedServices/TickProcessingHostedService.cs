using MarketData.Application.Ingestion;
using MarketData.Application.Options;

namespace MarketData.Presentation.Api.HostedServices;

public sealed class TickProcessingHostedService(
    RawMessageChannel rawChannel,
    TickIngestionPipeline pipeline,
    IngestionOptions options,
    ILogger<TickProcessingHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var workerCount = Math.Max(1, options.ProcessingWorkers);
        logger.LogInformation("Starting {WorkerCount} tick processing workers", workerCount);

        var workers = Enumerable.Range(1, workerCount)
            .Select(workerId => RunWorkerAsync(workerId, stoppingToken))
            .ToArray();

        await Task.WhenAll(workers);
    }

    private async Task RunWorkerAsync(int workerId, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var raw in rawChannel.ReadAllAsync(cancellationToken))
            {
                var result = await pipeline.ProcessAsync(raw, cancellationToken);
                if (result.Status == TickProcessingStatus.Failed)
                {
                    logger.LogWarning(
                        "Worker {WorkerId} failed to process tick from source {Source}: {Error}",
                        workerId,
                        raw.Source,
                        result.Error);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }
}
