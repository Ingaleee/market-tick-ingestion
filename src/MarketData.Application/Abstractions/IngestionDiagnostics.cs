using System.Diagnostics;

namespace MarketData.Application.Abstractions;

public static class IngestionDiagnostics
{
    public const string ActivitySourceName = "MarketData.Ingestion";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
}
