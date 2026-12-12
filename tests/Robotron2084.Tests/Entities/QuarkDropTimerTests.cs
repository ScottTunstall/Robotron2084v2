using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Models;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities;

/// <summary>
///     The quark's tank-drop TIMER (notes §87). The drop countdown is only advanced on the pass
///     that wraps the quark's idle animation — five animation frames, so six beats — which is why the
///     first tank arrives seconds after the quark does rather than on its second beat.
/// </summary>
public sealed class QuarkDropTimerTests
{
    private static readonly TimeSpan OneTickSpan = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    [Fact]
    public void TheFirstTankWaitsForWholeIdleAnimationCycles()
    {
        // SQUARE reads `ADDD #4 / CMPD #SQP4 / BLS SQ1` and puts `DEC PD2,U` on the WRAP
        // branch, so PD2 counts CYCLES of the idle animation: five animation frames to walk plus the
        // pass that wraps = six beats. With TDPTIM = 1 (the shortest first timer the ROM can
        // random number) the first tank is therefore due six beats after the quark starts running —
        // never on the next beat, which is what counting beats did and why the author saw
        // "the Quarks are dropping tanks WAY too quickly".
        var playField = CreateField(2);
        var bounds = playField.PlayfieldWall.PlayfieldBounds;

        var quark = new Quark(TestEntityParams.Create(new Random(4)), new IntVector2(bounds.X + 100, bounds.Y + 60), new QuarkWaveParams(10, 1));
        playField.FieldEntities.Quarks.Add(quark);

        var tick = 0;
        for (; tick < 800 && playField.FieldEntities.Tanks.Count(entity => !entity.IsDead()) == 0; tick++)
            playField.Update(OneTick());

        var beatTicks = (int)Math.Ceiling(QuarkTuning.BeatIntervalArcadeFrames * 1.2); // 6/5 a frame
        var oneCycle = (QuarkTuning.TravelAnimationFrames + 1) * beatTicks;

        Assert.True(playField.FieldEntities.Tanks.Count(entity => !entity.IsDead()) > 0, "the quark must eventually drop a tank");
        Assert.True(tick > oneCycle,
            $"the first tank came {tick} ticks after spawn; one idle cycle is {oneCycle}");
    }

    [Fact]
    public void TheIdlePhaseSurvivesManyBodiesWithoutDroppingAnything()
    {
        // The corollary: with the ROM's own first timer for a wave (TDPTIM 16 at wave 7) the
        // quark can idle for a long time. Measured over five seeds before §87 the FIRST drop
        // landed within 0-47 ticks; it now needs whole cycles of six beats, so a quark that
        // spawns mid-field cannot have dropped a tank after its first beat.
        var playField = CreateField(1);
        var bounds = playField.PlayfieldWall.PlayfieldBounds;

        var quark = new Quark(TestEntityParams.Create(new Random(11)), new IntVector2(bounds.X + 100, bounds.Y + 60), new QuarkWaveParams(10, 16));
        playField.FieldEntities.Quarks.Add(quark);

        for (var tick = 0; tick < ArcadeClock.ToPortTicksRoundedUp(QuarkTuning.BeatIntervalArcadeFrames) + 2; tick++)
            playField.Update(OneTick());

        Assert.Equal(0, playField.FieldEntities.Tanks.Count(entity => !entity.IsDead()));
        Assert.Equal(EntityLifeState.Alive, quark.LifeState);
    }

    private static PlayField CreateField(int seed)
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(7, SpheroidCount: 0, MaxDropsX2: 10,
            SpheroidDropDelay: 18,
            QuarkDropDelay: 16)).WithRandom(new Random(seed)).Build();
    }

    private static GameTime OneTick()
    {
        return new GameTime(TimeSpan.Zero, OneTickSpan);
    }
}
