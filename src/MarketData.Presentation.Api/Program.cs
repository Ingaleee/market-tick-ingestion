using MarketData.Application.Abstractions;
using MarketData.Application.Ingestion;
using MarketData.Application.State;
using MarketData.Infrastructure.DependencyInjection;
using MarketData.Presentation.Api.HostedServices;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddMarketDataInfrastructure(builder.Configuration);
builder.Services.AddHostedService<TickPersistenceHostedService>();
builder.Services.AddHostedService<ExchangeIngestionHostedService>();
builder.Services.AddHostedService<TickProcessingHostedService>();
builder.Services.AddHostedService<MetricsReporterHostedService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/", () => Results.Ok(new
{
    service = "MarketData ingestion platform",
    endpoints = new[] { "/health/live", "/health/ready", "/sources", "/stats", "/ticks/recent" }
}));

app.MapGet("/health/live", () => Results.Ok(new
{
    status = "live",
    checkedAt = DateTimeOffset.UtcNow
}));

app.MapGet("/health/ready", (ISourceStateStore sourceStates) =>
{
    var sources = sourceStates.Snapshot();
    var hasDegradedSources = sources.Any(static source =>
        source.Status is not (
            MarketData.Domain.Exchanges.ExchangeConnectionStatus.Connected or
            MarketData.Domain.Exchanges.ExchangeConnectionStatus.Connecting or
            MarketData.Domain.Exchanges.ExchangeConnectionStatus.Reconnecting));

    return hasDegradedSources
        ? Results.Ok(new { status = "degraded", sources })
        : Results.Ok(new { status = "ready", sources });
});

app.MapGet("/sources", (ISourceStateStore sourceStates) => Results.Ok(sourceStates.Snapshot()));

app.MapGet("/stats", (
    IngestionStatistics statistics,
    RawMessageChannel rawChannel,
    TickChannel tickChannel) => Results.Ok(new
{
    counters = statistics.Snapshot(),
    queues = new
    {
        rawDepth = rawChannel.Depth,
        tickDepth = tickChannel.Depth
    }
}));

app.MapGet("/ticks/recent", async (
    int? take,
    ITickRepository repository,
    CancellationToken cancellationToken) =>
{
    var ticks = await repository.GetRecentAsync(take ?? 25, cancellationToken);
    return Results.Ok(ticks.Select(static tick => new
    {
        tick.Id,
        source = tick.Source.Value,
        ticker = tick.Ticker.Value,
        tick.Price,
        tick.Volume,
        tick.ExchangeTimestamp,
        tick.ReceivedAt
    }));
});

app.Run();
