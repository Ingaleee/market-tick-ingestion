using MarketData.Domain.Ticks;

namespace MarketData.Application.Ingestion;

public interface ITickDeduplicator
{
    bool IsDuplicate(MarketTick tick);
}
