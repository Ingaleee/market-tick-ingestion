using MarketData.Domain.Common;

namespace MarketData.Domain.Ticks;

public readonly record struct Ticker
{
    public Ticker(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("Ticker cannot be empty.");
        }

        var normalized = value.Trim().Replace('/', '-').ToUpperInvariant();
        if (normalized.Length > 32)
        {
            throw new DomainException("Ticker cannot be longer than 32 symbols.");
        }

        Value = normalized;
    }

    public string Value { get; }

    public override string ToString() => Value;
}
