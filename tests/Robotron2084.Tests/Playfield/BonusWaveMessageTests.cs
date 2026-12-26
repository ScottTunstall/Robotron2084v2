using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Hud;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>"BONUS WAVE" is on the playfield as a bonus wave starts, and fades away in five seconds.</summary>
public sealed class BonusWaveMessageTests
{
    /// <summary>The size of the large font's letters, in arcade pixels.</summary>
    private static readonly Point LetterSize = new(6, 6);

    private static readonly GameTime TickGameTime = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    [Theory]
    [InlineData(0, 1f)]
    [InlineData(150, 0.5f)]
    [InlineData(300, 0f)]
    [InlineData(400, 0f)]
    public void ItFadesSteadilyToNothingInFiveSeconds(int ticks, float expectedOpacity)
    {
        var playField = CreateField(true);

        for (var tick = 0; tick < ticks; tick++)
            playField.Update(TickGameTime);

        Assert.Equal(expectedOpacity, playField.BonusWaveMessage!.GetOpacity(), 3);
    }

    [Fact]
    public void ItIsJustBelowWhereThePlayerStarts_AndDoesNotTouchThem()
    {
        var playField = CreateField(true);

        var top = ArcadeHud.GetLargeTextPositionInMiddle(playField.BonusWaveMessage!.GetArea(), 0, LetterSize.Y).Y;

        var gap = top - playField.Player.GetBounds().Bottom;
        Assert.InRange(gap, 1, ScreenSize.ToPortPixelsFromArcadePixels(LetterSize.Y));
    }

    [Fact]
    public void AnyOtherWaveHasNoMessage()
    {
        Assert.Null(CreateField(false).BonusWaveMessage);
    }

    private static PlayField CreateField(bool sayBonusWave)
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(8, SayBonusWave: sayBonusWave, TimeLimitInSeconds: 30)).Build();
    }
}
