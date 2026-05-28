using MarketData.Domain.Exchanges;

namespace MarketData.Application.Abstractions;

public interface ITickNormalizerRegistry
{
    ITickNormalizer GetRequired(ExchangeId source);
}
