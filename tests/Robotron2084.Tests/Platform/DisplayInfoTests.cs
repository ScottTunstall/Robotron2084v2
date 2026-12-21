using Microsoft.Xna.Framework;
using Robotron2084.Platform;
using Xunit;

namespace Robotron2084.Tests.Platform;

/// <summary>No game is running in these tests, so SDL has not been started and cannot answer.</summary>
public class DisplayInfoTests
{
    [Fact]
    public void GetDesktopResolution_WhenSdlCannotAnswer_IsOneByOne()
    {
        Assert.Equal(new Point(1, 1), DisplayInfo.GetDesktopResolution());
    }

    [Fact]
    public void GetWorkArea_WhenSdlCannotAnswer_IsOneByOne()
    {
        Assert.Equal(new Point(1, 1), DisplayInfo.GetWorkArea());
    }
}
