namespace WorkItems.Domain;

/// <summary>
/// Normalizes timestamps to UTC with microsecond precision, so a value
/// reads back from the database exactly as it was written.
/// </summary>
public static class UtcTimestamp
{
    private const long TicksPerMicrosecond = 10;

    public static DateTimeOffset From(DateTimeOffset value)
    {
        var utc = value.ToUniversalTime();
        return new DateTimeOffset(
            utc.Ticks - (utc.Ticks % TicksPerMicrosecond),
            TimeSpan.Zero);
    }
}
