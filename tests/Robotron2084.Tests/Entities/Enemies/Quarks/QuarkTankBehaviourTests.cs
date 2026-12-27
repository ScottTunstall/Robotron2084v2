using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Quarks;

/// <summary>
///     Notes 28 — pins the arcade behaviour. The quark
///     half was re-decoded from the Gospel in notes §51: the R5-based waypoint
///     model (speed proportional to distance, capped) was WRONG and made the quark
///     a dart; <c>SQVEL</c> has no distance term at all.
///     - quark = a random-speed DRIFT (RND(1..SQSPD) per axis, picked again every
///     RND(1..32) beats), never a constant-speed chase of the player;
///     - tank birth = quark position + (4, 12) screen px, clamped in-field, and
///     the tank picks its destination immediately (moves on its first frame).
/// </summary>
public sealed class QuarkTankBehaviourTests
{
    private static readonly TimeSpan OneTickSpan = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    [Fact]
    public void ANearLeftWallQuark_IsTurnedRight_WithinFiveColumnsNotFiveArcadePixels()
    {
        // ROM SQVEL: `CMPB #XMIN+5` is in columns, so a quark within 5 columns (10 arcade
        // pixels) of the left wall always picks a rightward speed. 15 port pixels in is
        // inside that margin, but outside a margin of 5 arcade pixels.
        for (var seed = 0; seed < 40; seed++)
        {
            var playField = CreateField(seed);
            var bounds = playField.PlayfieldWall.PlayfieldBounds;
            var quark = new Quark(TestEntityParams.Create(new Random(seed)), new IntVector2(bounds.X + 15, bounds.Y + 200), new QuarkWaveParams(10, 60));
            playField.PlayfieldEntities.Quarks.Add(quark);
            var startX = quark.Position.X;

            for (var tick = 0; tick < 12; tick++)
                playField.Update(OneTick());

            Assert.True(quark.Position.X >= startX,
                $"seed {seed}: the quark drifted left from {startX} to {quark.Position.X}");
        }
    }

    [Fact]
    public void Quark_DriftsSlowly_WithinTheField()
    {
        var playField = CreateField(1);
        var bounds = playField.PlayfieldWall.PlayfieldBounds;

        var quark = new Quark(TestEntityParams.Create(new Random(4)), new IntVector2(bounds.X + 20, bounds.Y + 8), new QuarkWaveParams(10, 60));
        playField.PlayfieldEntities.Quarks.Add(quark);

        var prev = quark.Position;
        var maxAxisSeen = 0;
        var aliveTicksSampled = 0;
        var pathLength = 0;
        var moved = false;

        for (var tick = 0; tick < 400; tick++)
        {
            playField.Update(OneTick());
            if (!quark.IsAlive())
                break;

            aliveTicksSampled++;
            var dx = Math.Abs(quark.Position.X - prev.X);
            var dy = Math.Abs(quark.Position.Y - prev.Y);
            moved |= dx + dy > 0;
            pathLength += dx + dy;

            Assert.True(quark.GetBounds().X >= bounds.X && quark.GetBounds().Right <= bounds.Right,
                $"tick {tick}: quark left the playfield horizontally");
            Assert.True(quark.GetBounds().Y >= bounds.Y && quark.GetBounds().Bottom <= bounds.Bottom,
                $"tick {tick}: quark left the playfield vertically");
            maxAxisSeen = Math.Max(maxAxisSeen, Math.Max(dx, dy));

            prev = quark.Position;
        }

        Assert.True(aliveTicksSampled >= 50, $"quark died after only {aliveTicksSampled} ticks");
        Assert.True(moved, "quark never moved");

        // ROM SQVEL: RND(1..SQSPD) x 4 (X) / x 8 (Y) in 1/256-COLUMN (X) and
        // 1/256-ROW (Y) per FRAME. A column is 2 px, which is exactly what the x4
        // vs x8 asymmetry cancels, so BOTH axes are the same speed on screen: at
        // SQSPD 60 the peak is 2.6 position units/tick (1.3 arcade px) per axis.
        // Measured over 600 ticks x 5 seeds: 1.05-1.28 units/tick/axis average
        // (31-38 arcade px/s - the quark crosses the field in ~7 s) and a peak
        // step of 3-4 units. 4 is legitimate: the random number can reach SQSPD 60 AND the
        // sub-pixel carry adds up to another whole unit -- so the peak bound is a
        // dart guard, not a precise pin; the AVERAGE is the real assertion.
        // The port used to derive the speed from the DISTANCE to a waypoint (the
        // R5-only decode), which darted at up to +/-16 px/tick and would blow both
        // bounds below.
        // Both bounds are in port px, so they follow the render scale: the peak step stays
        // under 2 arcade px on one axis, and the average path under 3.5 px a tick at 2x.
        Assert.True(maxAxisSeen <= ScreenSize.ToPortPixelsFromArcadePixels(2),
            $"axis step {maxAxisSeen} is too large for a sub-pixel drift");
        Assert.True(pathLength <= aliveTicksSampled * 3.5 * ScreenSize.PortPixelsPerArcadePixel,
            $"average path {pathLength / (double)aliveTicksSampled:F2} units/tick — that is a dart, not a drift");
    }

    [Fact]
    public void Quark_DropsTank_AtQuarkPositionPlusBirthOffset()
    {
        var playField = CreateField(1);

        // Random(10): first Next(2) == 1 → exactly one tank to drop.
        var quark = new Quark(TestEntityParams.Create(new Random(10)), new IntVector2(300, 200), new QuarkWaveParams(1, 1));
        playField.PlayfieldEntities.Quarks.Add(quark);

        // Robots are frozen until the game goes live at the start of the wave; the
        // first drop is due within 2 ticks after it ends.
        for (var tick = 0; tick < 200 && playField.PlayfieldEntities.Tanks.Count(entity => !entity.IsDead()) == 0; tick++)
            playField.Update(OneTick());

        var tank = Assert.Single(playField.PlayfieldEntities.Tanks);
        // The drop happens after the quark's own move in the same Update, so at
        // loop exit quark.Position IS the position at the moment of the drop.
        // The dropped tank is then BORN in place (MTANK) and does not move while
        // it grows, so the offset is exact — not the +-1 the old "moves on its
        // first frame" behaviour needed.
        // TNKDRP: +2 COLUMNS and +6 ROWS, with the row decremented first unless the
        // quark sits on the top wall — this quark is mid-field, so it is +5 rows.
        var spawn = quark.Position + new IntVector2(
            ScreenSize.ToPortPixelsFromColumns(TankTuning.BirthOffsetColumns),
            ScreenSize.ToPortPixelsFromArcadePixels(TankTuning.BirthOffsetRowsOffTopWall));
        Assert.Equal(spawn, tank.Position);
    }

    [Fact]
    public void Tank_BirthIsClampedInsideThePlayfield()
    {
        var playField = CreateField(1);
        var bounds = playField.PlayfieldWall.PlayfieldBounds;

        playField.MidWaveSpawners.TankSpawner.Spawn(new IntVector2(bounds.Right + 100, bounds.Bottom + 100));

        var tank = Assert.Single(playField.PlayfieldEntities.Tanks);
        Assert.True(tank.GetBounds().X >= bounds.X && tank.GetBounds().Right <= bounds.Right,
            "tank not inside horizontally");
        Assert.True(tank.GetBounds().Y >= bounds.Y && tank.GetBounds().Bottom <= bounds.Bottom,
            "tank not inside vertically");
    }

    [Fact]
    public void Tank_IsBornBeforeItMoves()
    {
        var playField = CreateField(1);

        // Robots are frozen until the game goes live at the start of the wave — run through it so
        // the tank's birth runs unfrozen.
        for (var tick = 0; tick < 130; tick++)
            playField.Update(OneTick());

        playField.MidWaveSpawners.TankSpawner.Spawn(new IntVector2(400, 200)); // 80 px right of the player start
        var tank = Assert.Single(playField.PlayfieldEntities.Tanks);
        var start = tank.Position;

        // ROM MTANK ("MINI TANK GROW"): a dropped tank plays four mini-tank
        // animation frames at NAP 12 fiftieths of a second each — 48 fiftieths of a second = 4.8x12 = 57.6
        // port ticks — and it does not move, aim or fire until they are done.
        // The old test asserted movement on the FIRST frame,
        // which was the wave-start TNKSTV path this port never uses.
        const int bornTicks = TankTuning.GrowSteps * TankTuning.GrowIntervalArcadeFrames * 6 / 5;

        for (var tick = 0; tick < bornTicks - 1; tick++)
        {
            playField.Update(OneTick());
            Assert.True(tank.IsGrowing(), $"tick {tick + 1}: the birth ended early");
        }

        // It finishes growing.
        while (tank.IsGrowing())
            playField.Update(OneTick());

        // MTANK walks the mini tank up-left as it grows: the four animation frames' own
        // (dx,dy) come to -2 columns and -6 rows (notes §53), so the full 14x16
        // tank ends up centred on the drop point instead of hanging off it. The
        // tolerance is one aim step (the update that ends the birth also lets the
        // tank move itself for the first time).
        var grown = start + new IntVector2(-ScreenSize.ToPortPixelsFromArcadePixels(4),
            -ScreenSize.ToPortPixelsFromArcadePixels(6));
        Assert.InRange(tank.Position.X, grown.X - 2, grown.X + 2);
        Assert.InRange(tank.Position.Y, grown.Y - 2, grown.Y + 2);

        // From here it is a normal tank, and it moves one pixel per axis per BEAT
        // (TNKSPD 2 + 1 = 3 fiftieths of a second ≈ 4 ticks) — not every tick like the port
        // used to.
        var beforeStep = tank.Position;
        for (var tick = 0; tick < 8 && tank.Position == beforeStep; tick++)
            playField.Update(OneTick());

        Assert.NotEqual(beforeStep, tank.Position);
    }

    [Fact]
    public void Tank_TreadAdvancesOnABeatAndNeverOtherwise()
    {
        var playField = CreateField(1);

        // Spawned before the game is live, so the tank is frozen: no robot
        // can beat while frozen, so the tread cannot move.
        playField.MidWaveSpawners.TankSpawner.Spawn(new IntVector2(400, 200));
        var tank = Assert.Single(playField.PlayfieldEntities.Tanks);

        var treadAtSpawn = tank.TreadFrameIndex;
        for (var tick = 0; tick < 20; tick++)
        {
            playField.Update(OneTick());
            Assert.Equal(treadAtSpawn, tank.TreadFrameIndex);
        }

        // ROM MTANK: the tank plays four birth animation frames before it can move, aim or
        // fire, so no beat happens while it is being born either.
        while (tank.IsGrowing())
        {
            playField.Update(OneTick());
            if (tank.IsGrowing())
                Assert.Equal(treadAtSpawn, tank.TreadFrameIndex);
        }

        // The tank's own routine takes over in the same pass, so its first beat is at once.
        Assert.NotEqual(treadAtSpawn, tank.TreadFrameIndex);
        treadAtSpawn = tank.TreadFrameIndex;

        // ROM TANK3 advances the tread animation frame on a BEAT, and a beat lands every 3rd
        // or 4th tick (TNKSPD 2 + 1 = 18 timer units, earned 5 a tick), so the
        // tread must run again well within 20 ticks. The port also bumped the counter
        // on every tick, which span the tread at twice the arcade rate -- between the
        // beats as well as on them -- and kept running it while the tank was frozen
        // and while it was still being born.
        var advanced = false;
        for (var tick = 0; tick < 20 && !advanced; tick++)
        {
            playField.Update(OneTick());
            advanced = tank.TreadFrameIndex != treadAtSpawn;
        }

        Assert.True(advanced, "the tread never advanced after the tank was born");
    }

    private static PlayField CreateField(int seed)
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(
            1,
            SpheroidCount: 0,
            MaxDropsX2: 10,
            SpheroidDropDelay: 30)).WithRandom(new Random(seed)).Build();
    }

    private static GameTime OneTick()
    {
        return new GameTime(TimeSpan.Zero, OneTickSpan);
    }
}
