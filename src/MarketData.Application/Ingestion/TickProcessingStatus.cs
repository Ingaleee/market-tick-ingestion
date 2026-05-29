namespace MarketData.Application.Ingestion;

public enum TickProcessingStatus
{
    Accepted = 0,
    Duplicate = 1,
    Failed = 2
}
