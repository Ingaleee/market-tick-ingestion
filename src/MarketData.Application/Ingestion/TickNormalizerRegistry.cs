using MarketData.Application.Abstractions;
using MarketData.Domain.Exchanges;

namespace MarketData.Application.Ingestion;

public sealed class TickNormalizerRegistry(IEnumerable<ITickNormalizer> normalizers) : ITickNormalizerRegistry
{
    private readonly IReadOnlyDictionary<ExchangeId, ITickNormalizer> _normalizers =
        normalizers.ToDictionary(static normalizer => normalizer.Source);

    public ITickNormalizer GetRequired(ExchangeId source)
    {
        if (_normalizers.TryGetValue(source, out var normalizer))
        {
            return normalizer;
        }

        throw new InvalidOperationException($"No tick normalizer registered for exchange '{source}'.");
    }
}
