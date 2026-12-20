using Robotron2084.Core;
using Xunit;

namespace Robotron2084.Tests.Core;

/// <summary>When the Christmas extras are out. Port only.</summary>
public sealed class XmasSeasonTests
{
    [Theory]
    [InlineData(11, 30, 23, false)]
    [InlineData(12, 1, 0, true)]
    [InlineData(12, 31, 23, true)]
    [InlineData(1, 1, 0, false)]
    public void TheSeason_IsTheWholeOfDecember_AndNoLonger(int month, int day, int hour, bool isSeason)
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, month, day, hour, 0, 0, TimeSpan.Zero));

        Assert.Equal(isSeason, XmasSeason.IsNow(timeProvider));
    }
}
