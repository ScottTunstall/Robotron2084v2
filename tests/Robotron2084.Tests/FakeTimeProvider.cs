namespace Robotron2084.Tests;

/// <summary>A clock that always says the same time, in a time zone with no offset.</summary>
/// <param name="now">The time it says.</param>
internal sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <summary>Makes a clock that says it is the middle of a month.</summary>
    /// <param name="month">The month, from 1 to 12.</param>
    public static FakeTimeProvider CreateForMonth(int month)
    {
        return new FakeTimeProvider(new DateTimeOffset(2026, month, 15, 12, 0, 0, TimeSpan.Zero));
    }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }
}
