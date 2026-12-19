using Microsoft.Xna.Framework;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Palette;
using Robotron2084.Session;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>The parameter objects of a playfield cannot be made with values that cannot be right (STR-15b).</summary>
public sealed class PlayfieldParamsTests
{
    private static readonly Rectangle Bounds = new(10, 10, 100, 100);

    [Fact]
    public void APlayerStateParams_RefusesAnythingMissing()
    {
        var input = new FakeInputSource();
        var lives = new LivesCounter(3);
        var score = new ScoreBoard(0);

        Assert.Throws<ArgumentNullException>(() => new PlayerStateParams(null!, lives, score));
        Assert.Throws<ArgumentNullException>(() => new PlayerStateParams(input, null!, score));
        Assert.Throws<ArgumentNullException>(() => new PlayerStateParams(input, lives, null!));
        Assert.Same(lives, new PlayerStateParams(input, lives, score).LivesCounter);
    }

    [Fact]
    public void PlayfieldPlayersParams_NeedsAFirstPlayer_ButNotASecond()
    {
        Assert.Throws<ArgumentNullException>(() => new PlayfieldPlayersParams(null!));

        var players = new PlayfieldPlayersParams(new PlayerStateParams(new FakeInputSource(), new LivesCounter(3), new ScoreBoard(0)));

        Assert.Null(players.SecondPlayer);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    [InlineData(-5, 100)]
    public void PlayfieldDisplayParams_RefusesABoxWithNoRoom(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PlayfieldDisplayParams(new Rectangle(0, 0, width, height), new WallColourCycle()));
    }

    [Fact]
    public void PlayfieldDisplayParams_RefusesNoWallColours_AndKeepsAValidBox()
    {
        Assert.Throws<ArgumentNullException>(() => new PlayfieldDisplayParams(Bounds, null!));
        Assert.Equal(Bounds, new PlayfieldDisplayParams(Bounds, new WallColourCycle()).InnerBounds);
    }

    [Fact]
    public void WaveStartParams_RefusesAMissingWaveOrBugs_AndAPlaceBelowZero()
    {
        Assert.Throws<ArgumentNullException>(() => new WaveStartParams(null!, new ArcadeBugParams()));
        Assert.Throws<ArgumentNullException>(() => new WaveStartParams(new WaveParams(1), null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WaveStartParams(new WaveParams(1), new ArcadeBugParams(), [2, -1]));
        Assert.Equal([0, 2], new WaveStartParams(new WaveParams(1), new ArcadeBugParams(), [0, 2]).FamilySlotsLeftOver);
    }
}
