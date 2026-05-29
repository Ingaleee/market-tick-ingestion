using System.Globalization;
using System.Text.Json;

namespace MarketData.Infrastructure.Normalizers;

internal static class JsonParsing
{
    public static string RequiredString(this JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            throw new FormatException($"Required property '{propertyName}' is missing.");
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString() ?? throw new FormatException($"Property '{propertyName}' is empty."),
            JsonValueKind.Number => property.GetRawText(),
            _ => throw new FormatException($"Property '{propertyName}' must be string or number.")
        };
    }

    public static decimal RequiredDecimal(this JsonElement element, string propertyName)
        => decimal.Parse(element.RequiredString(propertyName), NumberStyles.Number, CultureInfo.InvariantCulture);

    public static DateTimeOffset RequiredTimestamp(this JsonElement element, string propertyName)
    {
        var value = element.RequiredString(propertyName);
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
    }

    public static DateTimeOffset RequiredUnixMilliseconds(this JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) || !property.TryGetInt64(out var unixMilliseconds))
        {
            throw new FormatException($"Property '{propertyName}' must be unix milliseconds.");
        }

        return DateTimeOffset.FromUnixTimeMilliseconds(unixMilliseconds);
    }
}
