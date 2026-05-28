using MarketData.Domain.Exchanges;

namespace MarketData.Application.Abstractions;

public interface IIngestionMetrics
{
    void RawReceived(ExchangeId source);

    void Normalized(ExchangeId source);

    void Duplicate(ExchangeId source);

    void Persisted(ExchangeId source, int count);

    void Failed(ExchangeId source, string stage);

    void Reconnected(ExchangeId source);

    void ProcessingLatency(ExchangeId source, TimeSpan elapsed);

    void PersistenceLatency(int batchSize, TimeSpan elapsed);
}
