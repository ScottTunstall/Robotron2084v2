using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     The arcade's main loop (<c>$D196</c>) runs behind when there is a lot on the screen, which slows the robots but not
///     the player, whom the interrupt moves (<c>$DC72</c>). The limits are what was measured on the arcade program (notes §176).
/// </summary>
public sealed class ArcadeSlowdownTests
{
    private const int GruntStepArcadePixels = 4;
    private const int TicksMeasured = 900;

    [Fact]
    public void WithLittleOnThePlayfield_TheRobotsNeverMissATick()
    {
        // The strips the wave appears in take time as well, so the count starts once they have gone.
        var playField = CreateLiveField(new WaveParams(1, GruntCount: 5));
        Assert.True(CountMissedTicks(playField) > 0, "the arcade is slow while the wave appears");

        Assert.Equal(0, CountMissedTicks(playField));
    }

    /// <summary>
    ///     The arcade's average turns a second for the robots, with the player moving and not firing. The port's must be no
    ///     more, and not so few that the wave is slow.
    /// </summary>
    /// <param name="wave">The wave.</param>
    /// <param name="arcadeTurnsPerSecond">The arcade's turns a second, measured.</param>
    [Theory]
    [InlineData(4, 47.8)]
    [InlineData(6, 49.6)]
    [InlineData(8, 45.7)]
    [InlineData(11, 42.9)]
    [InlineData(13, 45.0)]
    public void OnABusyWave_TheRobotsGetNoMoreTurnsThanInTheArcade(int wave, double arcadeTurnsPerSecond)
    {
        const double MostTurnsBelowTheArcade = 10;
        var playField = CreateLiveField(new WaveTableReader().ReadWave(wave, GameStyle.Classic, GameMode.OnePlayer));
        var shareTaken = 1 - (CountMissedTicks(playField) / (double)TicksMeasured);
        Assert.InRange(shareTaken * ArcadeClock.ArcadeFramesPerSecond, arcadeTurnsPerSecond - MostTurnsBelowTheArcade, arcadeTurnsPerSecond);
    }

    [Fact]
    public void ThePlayerIsNotSlowedDown_AndGruntsAtTheirFastestAreSlowerThanThePlayer()
    {
        var movingRight = new FakeInputSource(new PlayerInputState(new IntVector2(1, 0), false));
        var playField = new PlayFieldBuilder().WithInput(movingRight).WithParameters(CreateFastGrunts()).Build();
        playField.SkipWaveStart();
        var startX = playField.Player.Position.X;
        var steps = 0;
        for (var tick = 0; tick < ArcadeClock.PortTicksPerSecond; tick++)
        {
            playField.Update(new GameTime());
            if (!playField.IsRobotsTickMissed)
                steps += playField.PlayfieldEntities.Grunts.Count(grunt => grunt.SteppedThisUpdate);
        }

        var playerPixels = playField.Player.Position.X - startX;
        var gruntPixels = ScreenSize.ToPortPixelsFromArcadePixels(steps * GruntStepArcadePixels) / playField.PlayfieldEntities.Grunts.Count;
        Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(ArcadeClock.PortTicksPerSecond), playerPixels);
        Assert.InRange(gruntPixels, 1, playerPixels * 5 / 6);
    }

    private static int CountMissedTicks(PlayField playField)
    {
        var missed = 0;
        for (var tick = 0; tick < TicksMeasured; tick++)
        {
            playField.Update(new GameTime());
            if (playField.IsRobotsTickMissed)
                missed++;
        }

        return missed;
    }

    /// <summary>A crowd of grunts that step on every beat, which is as fast as they ever go.</summary>
    private static WaveParams CreateFastGrunts()
    {
        return new WaveParams(9, GruntCount: 40, GruntMoveDelay: 1, ShortestGruntMoveDelay: 1);
    }

    private static PlayField CreateLiveField(WaveParams waveParams)
    {
        var playField = new PlayFieldBuilder().WithParameters(waveParams).Build();
        while (!playField.IsLive())
            playField.Update(new GameTime());

        return playField;
    }
}
