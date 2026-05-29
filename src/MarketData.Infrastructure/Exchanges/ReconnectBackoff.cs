namespace MarketData.Infrastructure.Exchanges;

public static class ReconnectBackoff
{
    public static TimeSpan NextDelay(int attempt)
    {
        var cappedAttempt = Math.Clamp(attempt, 0, 6);
        var exponentialMilliseconds = Math.Pow(2, cappedAttempt) * 250;
        var jitterMilliseconds = Random.Shared.Next(50, 250);
        return TimeSpan.FromMilliseconds(Math.Min(exponentialMilliseconds + jitterMilliseconds, 10_000));
    }
}
