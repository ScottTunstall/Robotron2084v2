using Microsoft.Xna.Framework;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Spheroids;

/// <summary>
///     The spheroid's sprite CHAIN (notes §56.2 as corrected by §90) — `OPICT += 4` once
///     per beat (`NAP 2` = 3 fiftieths of a second = 3.6 port ticks), where the wrap boundary decides
///     how many animation frames a phase has:
///     <list type="bullet">
///         <item>
///             `CIRCLE` (`ANIMATE_SPHEROID`) and `CIRC3L` both compare against `CIRP4`
///             (`CMPD #$1502`), so the idle spin and the ESCAPE cycle FIVE animation frames, CIRP0..CIRP4;
///         </item>
///         <item>
///             `CIRC2L` compares against `CIRP7` (`CMPD #$150E`), so the drop phase cycles
///             all eight.
///         </item>
///     </list>
///     The escape used to advance its animation frame on every port TICK and only ever showed
///     CIRP0..CIRP3 — 3.6x the arcade's rate, and an animation frame short. A spheroid is also BORN on CIRP4 (MPROB stores the `MKPROB`
///     animation frame argument in OPICT), not on the dot.
/// </summary>
public sealed class SpheroidAnimationTests
{
    private static readonly TimeSpan OneTickSpan = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    [Fact]
    public void ASpheroidIsBornOnCIRP4()
    {
        // MPROB: `LDD ,U++ / STD OLDPIC,X / STD OPICT,X` — the animation frame argument of
        // `MKPROB CIRCLE,CIRP4,CIRKIL` becomes the new object's OPICT, so the very
        // first animation frame on screen is the medium ring, not the dot.
        var playField = CreateField(11);

        Assert.Equal(4, playField.PlayfieldEntities.Spheroids[0].AnimationFrameIndex);
    }

    [Fact]
    public void TheEscapeSpinsTheIdleFiveAnimationFrames_OneAnimationFramePerBeat()
    {
        // How long the escape lasts depends on where the seeded bounce leaves the
        // spheroid, so several seeds are tried (deterministically, in order) and the
        // first that runs at least a full five-animation-frame cycle is the one asserted on.
        // Every observed change is checked for EVERY seed, so a fast strobe cannot
        // hide in the short escapes.
        for (var seed = 1; seed <= 40; seed++)
        {
            var shown = GetEscapeAnimationFrames(seed);
            if (shown.Count >= 5)
            {
                // CIRP4 — the frame the port never showed — is part of the cycle.
                Assert.Contains(4, shown);
                return;
            }
        }

        Assert.Fail("no seed produced a full five-animation-frame escape cycle to judge");
    }

    [Fact]
    public void TheSpinPhaseNeverShowsADropAnimationFrame()
    {
        // The same drive, watching the phases as they go: the idle spin (CIRCLE) is
        // limited to CIRP0..CIRP4, and CIRP5 is the first animation frame only the drop phase
        // (CIRC2L) can show — which is also how this test tells the phases apart.
        var playField = CreateField(3);
        var spheroid = playField.PlayfieldEntities.Spheroids[0];

        var shown = new List<int>();
        for (var tick = 1; tick <= 4000 && !spheroid.IsEscaping; tick++)
        {
            if (tick <= WaveStartTicks.UntilLive(playField))
                playField.Update(OneTick()); // run through the start of the wave
            else
                spheroid.Update(OneTick(), playField);

            shown.Add(spheroid.AnimationFrameIndex);
        }

        var spinAnimationFrames = shown.TakeWhile(index => index <= 4).ToHashSet();
        var dropAnimationFrames = shown.SkipWhile(index => index <= 4).ToHashSet();
        Assert.NotEmpty(spinAnimationFrames);
        Assert.All(spinAnimationFrames, index => Assert.InRange(index, 0, 4));
        Assert.Contains(5, dropAnimationFrames);
        Assert.Contains(7, dropAnimationFrames);
    }

    /// <summary>Follows a spheroid's whole escape, checks each change of its animation frame, and gets every frame it changed to.</summary>
    private static List<int> GetEscapeAnimationFrames(int seed)
    {
        var (playField, spheroid) = DriveToEscape(seed);
        var previous = spheroid.AnimationFrameIndex;
        var lastChangeTick = 0;
        var shown = new List<int>();

        for (var tick = 1; tick <= 600 && !spheroid.IsDead(); tick++)
        {
            spheroid.Update(OneTick(), playField);

            if (spheroid.AnimationFrameIndex == previous)
                continue;

            // One animation frame per `NAP 2` beat: 2.4 port ticks each, which the
            // clock-unit clock lands 2 and 3 ticks apart. The per-tick strobe was 1.
            Assert.True(
                tick - lastChangeTick >= 2,
                $"seed {seed}: animation frame changed {tick - lastChangeTick} tick(s) after the last one");

            // The chain only ever advances one entry (`ADDD #4`) or wraps to CIRP0.
            Assert.True(
                spheroid.AnimationFrameIndex == 0 || spheroid.AnimationFrameIndex == previous + 1,
                $"seed {seed}: animation frame jumped {previous} -> {spheroid.AnimationFrameIndex}");

            // CIRC3L wraps at CIRP4, so the escape shows 0..4 and NEVER a
            // drop-phase animation frame.
            Assert.InRange(spheroid.AnimationFrameIndex, 0, 4);

            lastChangeTick = tick;
            previous = spheroid.AnimationFrameIndex;
            shown.Add(previous);
        }

        return shown;
    }

    /// <summary>
    ///     ENFNUM 2 + CDPTIM 3: the initial countdown is 1..3 five-animation-frame wraps, the drop
    ///     phase's is always 1 (CDPTIM/4 = 0), and `ceil(RND(1..2)/2)` = 1 enforcer — so the
    ///     first drop ends the drop phase and the spheroid escapes almost at once.
    /// </summary>
    private static PlayField CreateField(int seed)
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(
            1,
            SpheroidCount: 1,
            MaxEnforcersPerSpheroidX2: 2,
            SpheroidDropDelay: 3)).WithRandom(new Random(seed)).Build();
    }

    /// <summary>
    ///     Drives one spheroid (seeded, so this is deterministic) through the start of the wave
    ///     and on into its escape phase. Dropped enforcers are never updated, so they cannot
    ///     kill the standing player and freeze the field.
    /// </summary>
    private static (PlayField PlayField, Spheroid Spheroid) DriveToEscape(int seed)
    {
        var playField = CreateField(seed);
        var spheroid = playField.PlayfieldEntities.Spheroids[0];

        for (var tick = 1; tick <= WaveStartTicks.UntilLive(playField); tick++)
            playField.Update(OneTick());

        for (var guard = 0; guard < 4000 && !spheroid.IsEscaping; guard++)
            spheroid.Update(OneTick(), playField);

        Assert.True(spheroid.IsEscaping, "the spheroid never reached its escape phase");
        return (playField, spheroid);
    }

    private static GameTime OneTick()
    {
        return new GameTime(TimeSpan.Zero, OneTickSpan);
    }
}
