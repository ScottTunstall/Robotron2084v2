using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Spheroids;

/// <summary>
///     Pins where the spheroid's escape gives up (ROM <c>CIRC3L</c>: <c>CMPA #XMIN+3</c> /
///     <c>CMPA #XMAX-10</c>, i.e. column 10 and column 133 of the video buffer). The exit is
///     only tested on the beat that wraps an animation frame cycle, so a spheroid leaves on the first
///     wrap beat past the line, never exactly on it.
/// </summary>
/// <remarks>
///     This class exists because the two exits are measured from DIFFERENT origins
///     in the port and one of them must be wrong; the test pins today's behaviour so that a
///     change to it is deliberate. See the open question in the code review's A03.
/// </remarks>
public sealed class SpheroidEscapeTests
{
    private static readonly TimeSpan OneTickSpan = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    [Fact]
    public void TheRightEscapeExitIsMeasuredFromTheScreenOrigin()
    {
        var rightExit = ScreenSize.ToPortPixelsFromArcadePixels(2 * SpheroidTuning.EscapeExitRightColumn);

        // The left exit is `bounds.X + Scaled(2 * 10)` = 80 (40 of playfield + 40 of
        // margin); the right exit is Scaled(2 * 133) = 532 with NO playfield term, so
        // it is anchored to the screen's origin instead of the playfield's. The two
        // cannot both be right. This test pins the right one as it stands today: the
        // spheroid leaves on the first wrap beat past 532, i.e. BEFORE
        // bounds.X + 532 = 572. It does not endorse the line, only freezes it.
        for (var seed = 1; seed <= 40; seed++)
        {
            var playField = CreateField(seed);
            var spheroid = playField.PlayfieldEntities.Spheroids[0];

            if (!StartEscape(playField, spheroid) || FollowRightwardEscape(playField, spheroid) is not { } escape)
                continue;

            // The line sits between the last wrap beat that did not trigger the exit and
            // the one that did.
            Assert.True(
                escape.LastWrapBeatX < rightExit,
                $"seed {seed}: a wrap beat at x {escape.LastWrapBeatX} was already past the exit line {rightExit}");
            Assert.True(
                escape.DeathX >= rightExit,
                $"seed {seed}: the spheroid left at x {escape.DeathX}, short of the exit line {rightExit}");
            return;
        }

        Assert.Fail("no seed escaped to the right");
    }

    private static PlayField CreateField(int seed)
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(
            1,
            SpheroidCount: 1,
            MaxDropsX2: 2,
            SpheroidDropDelay: 3)).WithRandom(new Random(seed)).Build();
    }

    /// <summary>Follows an escape to its end, recording the last animation-frame wrap beat and where the spheroid left.</summary>
    /// <returns>The two X positions, or null when the spheroid went left or never left the field.</returns>
    private static (int LastWrapBeatX, int DeathX)? FollowRightwardEscape(PlayField playField, Spheroid spheroid)
    {
        var startX = spheroid.Position.X;
        var lastWrapBeatX = startX;
        var previousAnimationFrame = spheroid.AnimationFrameIndex;

        for (var tick = 0; tick < 900; tick++)
        {
            spheroid.Update(OneTick(), playField);

            if (spheroid.Position.X < startX)
                return null; // this seed escaped leftwards

            if (spheroid.IsDead())
                return (lastWrapBeatX, spheroid.Position.X);

            if (spheroid.AnimationFrameIndex < previousAnimationFrame)
                lastWrapBeatX = spheroid.Position.X;

            previousAnimationFrame = spheroid.AnimationFrameIndex;
        }

        return null;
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
