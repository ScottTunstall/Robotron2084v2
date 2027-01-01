using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Spheroids;

/// <summary>
///     Pins where an escaping spheroid disappears (<c>TIME_FOR_SPHEROID_TO_EXIT_PRONTO</c>, <c>$1222</c>). It is only
///     tested at the end of a spin, so a spheroid leaves at the end of the first spin that has taken it past the line.
/// </summary>
public sealed class SpheroidEscapeTests
{
    private static readonly TimeSpan OneTickSpan = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    /// <summary><c>$1241</c>, <c>CMPA #$0A</c> and <c>$1245</c>, <c>CMPA #$85</c>, inside walls drawn at <c>$06</c> and <c>$90</c>.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnEscapingSpheroidDisappearsNextToTheSideWall(bool escapesRight)
    {
        var escapesFollowed = 0;
        for (var seed = 1; seed <= 60; seed++)
        {
            var playField = CreateField(seed);
            var spheroid = playField.PlayfieldEntities.Spheroids[0];
            if (!StartEscape(playField, spheroid) || FollowEscape(playField, spheroid, escapesRight) is not { } escape)
                continue;

            escapesFollowed++;
            AssertDisappearsNextToTheSideWall(seed, playField.GetPlayfieldBounds(), escapesRight, escape);
        }

        Assert.True(escapesFollowed >= 5, $"only {escapesFollowed} escapes were followed");
    }

    private static void AssertDisappearsNextToTheSideWall(int seed, Rectangle bounds, bool escapesRight, (int LastWrapBeatX, int DeathX) escape)
    {
        if (escapesRight)
        {
            var exit = bounds.Right - ScreenSize.ToPortPixelsFromColumns(0x90 - 0x85);
            Assert.True(escape.LastWrapBeatX < exit, $"seed {seed}: still there at x {escape.LastWrapBeatX}, past {exit}");
            Assert.True(escape.DeathX >= exit, $"seed {seed}: left at x {escape.DeathX}, short of {exit}");
        }
        else
        {
            var firstPixelInsideExit = bounds.X + ScreenSize.ToPortPixelsFromColumns(0x0A - 0x07 + 1);
            Assert.True(escape.LastWrapBeatX >= firstPixelInsideExit, $"seed {seed}: still there at x {escape.LastWrapBeatX}");
            Assert.True(escape.DeathX < firstPixelInsideExit, $"seed {seed}: left at x {escape.DeathX}");
        }
    }

    private static PlayField CreateField(int seed)
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(
            1,
            SpheroidCount: 1,
            MaxEnforcersPerSpheroidX2: 2,
            SpheroidDropDelay: 3)).WithRandom(new Random(seed)).Build();
    }

    /// <summary>Follows an escape to its end, recording where the spheroid was at the end of its last whole spin and where it left.</summary>
    /// <returns>The two X positions, or null when the spheroid went the other way or never finished a spin on the way.</returns>
    private static (int LastWrapBeatX, int DeathX)? FollowEscape(PlayField playField, Spheroid spheroid, bool escapesRight)
    {
        var startX = spheroid.Position.X;
        List<(int AnimationFrame, int X)> path = [(spheroid.AnimationFrameIndex, startX)];
        do
        {
            spheroid.Update(OneTick(), playField);
            if (IsGoingTheOtherWay(spheroid.Position.X - startX, escapesRight))
                return null;

            path.Add((spheroid.AnimationFrameIndex, spheroid.Position.X));
        }
        while (path.Count <= 900 && !spheroid.IsDead());

        return spheroid.IsDead() ? GetEndOfEscape(path) : null;
    }

    private static bool IsGoingTheOtherWay(int distanceRight, bool escapesRight)
    {
        return distanceRight != 0 && distanceRight > 0 != escapesRight;
    }

    /// <summary>Gets where an escape ended. Its last tick, the one it disappeared on, does not count as a beat.</summary>
    private static (int LastWrapBeatX, int DeathX)? GetEndOfEscape(List<(int AnimationFrame, int X)> path)
    {
        var lastWrapBeat = Enumerable.Range(1, path.Count - 2)
            .LastOrDefault(tick => path[tick].AnimationFrame < path[tick - 1].AnimationFrame);

        return lastWrapBeat == 0 ? null : (path[lastWrapBeat].X, path[^1].X);
    }

    private static GameTime OneTick()
    {
        return new GameTime(TimeSpan.Zero, OneTickSpan);
    }

    /// <summary>Runs through the start of the wave, then runs the spheroid until it starts escaping.</summary>
    /// <returns>True when the spheroid is escaping.</returns>
    private static bool StartEscape(PlayField playField, Spheroid spheroid)
    {
        for (var tick = 0; tick < WaveStartTicks.UntilLive(playField); tick++)
            playField.Update(OneTick());

        for (var guard = 0; guard < 4000 && !spheroid.IsEscaping; guard++)
            spheroid.Update(OneTick(), playField);

        return spheroid.IsEscaping;
    }
}
