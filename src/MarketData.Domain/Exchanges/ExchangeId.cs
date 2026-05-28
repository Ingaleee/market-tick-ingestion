using MarketData.Domain.Common;

namespace MarketData.Domain.Exchanges;

public readonly record struct ExchangeId
{
    public ExchangeId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("Exchange id cannot be empty.");
        }

        Value = value.Trim().ToLowerInvariant();
    }

    public string Value { get; }

    public override string ToString() => Value;
}
