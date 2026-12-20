namespace Robotron2084.Tests;

/// <summary>A clock that always says the same time, in a time zone with no offset.</summary>
/// <param name="now">The time it says.</param>
internal sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }
}
