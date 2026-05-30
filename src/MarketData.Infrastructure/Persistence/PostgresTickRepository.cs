using MarketData.Application.Abstractions;
using MarketData.Domain.Exchanges;
using MarketData.Domain.Ticks;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

namespace MarketData.Infrastructure.Persistence;

public sealed class PostgresTickRepository(
    PostgresOptions options,
    ILogger<PostgresTickRepository> logger) : ITickRepository
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(options.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var sql = """
            create table if not exists raw_ticks (
                id uuid primary key,
                source text not null,
                ticker text not null,
                price numeric(28, 10) not null,
                volume numeric(28, 10) not null,
                exchange_timestamp timestamptz not null,
                received_at timestamptz not null,
                raw_payload jsonb not null,
                inserted_at timestamptz not null default now()
            );

            create unique index if not exists ux_raw_ticks_dedup
                on raw_ticks (source, ticker, price, volume, exchange_timestamp);

            create index if not exists ix_raw_ticks_received_at
                on raw_ticks (received_at desc);
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
        logger.LogInformation("PostgreSQL schema for raw ticks is ready");
    }

    public async Task<TickPersistenceResult> SaveBatchAsync(
        IReadOnlyCollection<MarketTick> ticks,
        CancellationToken cancellationToken)
    {
        if (ticks.Count == 0)
        {
            return TickPersistenceResult.Empty;
        }

        await using var connection = new NpgsqlConnection(options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await CreateStageTableAsync(connection, transaction, cancellationToken);
        await CopyToStageAsync(connection, ticks, cancellationToken);
        var insertedBySource = await InsertFromStageAsync(connection, transaction, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new TickPersistenceResult(ticks.Count, insertedBySource.Values.Sum(), insertedBySource);
    }

    private static async Task CreateStageTableAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            create temporary table raw_ticks_stage (
                id uuid not null,
                source text not null,
                ticker text not null,
                price numeric(28, 10) not null,
                volume numeric(28, 10) not null,
                exchange_timestamp timestamptz not null,
                received_at timestamptz not null,
                raw_payload jsonb not null
            ) on commit drop;
            """, connection, transaction);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task CopyToStageAsync(
        NpgsqlConnection connection,
        IReadOnlyCollection<MarketTick> ticks,
        CancellationToken cancellationToken)
    {
        await using var importer = await connection.BeginBinaryImportAsync("""
            copy raw_ticks_stage
                (id, source, ticker, price, volume, exchange_timestamp, received_at, raw_payload)
            from stdin (format binary)
            """, cancellationToken);

        foreach (var tick in ticks)
        {
            await importer.StartRowAsync(cancellationToken);
            await importer.WriteAsync(tick.Id, NpgsqlDbType.Uuid, cancellationToken);
            await importer.WriteAsync(tick.Source.Value, NpgsqlDbType.Text, cancellationToken);
            await importer.WriteAsync(tick.Ticker.Value, NpgsqlDbType.Text, cancellationToken);
            await importer.WriteAsync(tick.Price, NpgsqlDbType.Numeric, cancellationToken);
            await importer.WriteAsync(tick.Volume, NpgsqlDbType.Numeric, cancellationToken);
            await importer.WriteAsync(tick.ExchangeTimestamp.UtcDateTime, NpgsqlDbType.TimestampTz, cancellationToken);
            await importer.WriteAsync(tick.ReceivedAt.UtcDateTime, NpgsqlDbType.TimestampTz, cancellationToken);
            await importer.WriteAsync(tick.RawPayload, NpgsqlDbType.Jsonb, cancellationToken);
        }

        await importer.CompleteAsync(cancellationToken);
    }

    private static async Task<IReadOnlyDictionary<ExchangeId, int>> InsertFromStageAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            insert into raw_ticks
                (id, source, ticker, price, volume, exchange_timestamp, received_at, raw_payload)
            select id, source, ticker, price, volume, exchange_timestamp, received_at, raw_payload
            from raw_ticks_stage
            on conflict (source, ticker, price, volume, exchange_timestamp) do nothing
            returning source;
            """, connection, transaction);

        var insertedBySource = new Dictionary<ExchangeId, int>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var source = new ExchangeId(reader.GetString(0));
            insertedBySource[source] = insertedBySource.GetValueOrDefault(source) + 1;
        }

        return insertedBySource;
    }

    public async Task<IReadOnlyCollection<MarketTick>> GetRecentAsync(int take, CancellationToken cancellationToken)
    {
        var safeTake = Math.Clamp(take, 1, 500);

        await using var connection = new NpgsqlConnection(options.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new NpgsqlCommand("""
            select id, source, ticker, price, volume, exchange_timestamp, received_at, raw_payload::text
            from raw_ticks
            order by received_at desc
            limit @take;
            """, connection);
        command.Parameters.AddWithValue("take", safeTake);

        var ticks = new List<MarketTick>(safeTake);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            ticks.Add(new MarketTick(
                reader.GetGuid(0),
                new ExchangeId(reader.GetString(1)),
                new Ticker(reader.GetString(2)),
                reader.GetDecimal(3),
                reader.GetDecimal(4),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc)),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc)),
                reader.GetString(7)));
        }

        return ticks;
    }
}
