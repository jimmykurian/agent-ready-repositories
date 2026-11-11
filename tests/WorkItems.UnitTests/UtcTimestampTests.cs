using WorkItems.Domain;

namespace WorkItems.UnitTests;

public sealed class UtcTimestampTests
{
    [Fact]
    public void From_converts_to_utc_without_changing_the_instant()
    {
        var local = new DateTimeOffset(
            2026, 11, 11, 4, 30, 0, TimeSpan.FromHours(-5));

        var result = UtcTimestamp.From(local);

        Assert.Equal(TimeSpan.Zero, result.Offset);
        Assert.Equal(local.UtcDateTime, result.UtcDateTime);
    }

    [Fact]
    public void From_truncates_to_whole_microseconds()
    {
        var withTicks = new DateTimeOffset(
            2026, 11, 11, 9, 30, 0, TimeSpan.Zero).AddTicks(1_234_567);

        var result = UtcTimestamp.From(withTicks);

        Assert.Equal(0, result.Ticks % 10);
        Assert.Equal(withTicks.AddTicks(-7), result);
    }
}
