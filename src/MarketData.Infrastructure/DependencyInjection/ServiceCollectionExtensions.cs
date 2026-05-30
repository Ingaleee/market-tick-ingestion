using MarketData.Application.Abstractions;
using MarketData.Application.Ingestion;
using MarketData.Application.Options;
using MarketData.Application.State;
using MarketData.Domain.Exchanges;
using MarketData.Infrastructure.Exchanges;
using MarketData.Infrastructure.Normalizers;
using MarketData.Infrastructure.Observability;
using MarketData.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MarketData.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMarketDataInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var ingestionOptions = configuration.GetSection("Ingestion").Get<IngestionOptions>() ?? new IngestionOptions();
        var batchOptions = configuration.GetSection("BatchWriter").Get<BatchWriterOptions>() ?? new BatchWriterOptions();
        var deduplicationOptions = configuration.GetSection("Deduplication").Get<DeduplicationOptions>() ?? new DeduplicationOptions();
        var connectionString = configuration.GetConnectionString("MarketData")
            ?? "Host=localhost;Port=5432;Database=marketdata;Username=marketdata;Password=marketdata";

        services.AddSingleton(ingestionOptions);
        services.AddSingleton(batchOptions);
        services.AddSingleton(deduplicationOptions);
        services.AddSingleton(new PostgresOptions(connectionString));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IngestionStatistics>();
        services.AddSingleton<ISourceStateStore, SourceStateStore>();
        services.AddSingleton<IIngestionMetrics, IngestionMetrics>();
        services.AddSingleton(static provider =>
        {
            var options = provider.GetRequiredService<IngestionOptions>();
            return new RawMessageChannel(options.RawChannelCapacity);
        });
        services.AddSingleton(static provider =>
        {
            var options = provider.GetRequiredService<IngestionOptions>();
            return new TickChannel(options.TickChannelCapacity);
        });

        services.AddSingleton<ITickDeduplicator, SlidingWindowTickDeduplicator>();
        services.AddSingleton<ITickNormalizer, BinanceLikeTickNormalizer>();
        services.AddSingleton<ITickNormalizer, KrakenLikeTickNormalizer>();
        services.AddSingleton<ITickNormalizer, CoinbaseLikeTickNormalizer>();
        services.AddSingleton<ITickNormalizerRegistry, TickNormalizerRegistry>();
        services.AddSingleton<TickIngestionPipeline>();
        services.AddSingleton<BatchTickWriter>();
        services.AddSingleton<ITickRepository, PostgresTickRepository>();

        foreach (var source in ingestionOptions.Sources.Where(static source => source.Enabled))
        {
            services.AddSingleton<IExchangeClient>(provider =>
                ActivatorUtilities.CreateInstance<WebSocketExchangeClient>(
                    provider,
                    source,
                    new ExchangeId(source.Source)));
        }

        return services;
    }
}
