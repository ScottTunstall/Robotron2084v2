using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Missiles.Sparks;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Missiles.Sparks;

/// <summary>
///     Notes 27 — the port re-checked against the R5 disasm:
///     - life = RND(0..15)+20 cycles x 4 arcade frames = 80..140 arcade frames
///     (1.6-2.8 s), NOT the spec's 10-15 s;
///     - the mover ($DCFF) REJECTS an axis update that would push the sprite
///     out of the playfield: the spark clamps/slides at the wall and dies on
///     its life — it never leaves the playfield and never dies at the wall;
///     - aim = per-axis velocity proportional to player distance (ROM delta =
///     4 x (distance + RND(0..31)-16) subpixels/frame), with a random
///     curvature integrated into the velocity.
/// </summary>
public sealed class SparkTests
{
    private static readonly TimeSpan OneTickSpan = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    [Fact]
    public void AccelerationAndAimJitter_AreInColumnsSidewaysAndRowsUpAndDown()
    {
        // ROM ENFSHT: OXV/OYV are in 1/256 of a column / of a row per frame, and a column is
        // twice a row, so a sideways unit of acceleration is twice an up-and-down one.
        const int subpixelsPerPortPxPerMove = ScreenSize.SubpixelsPerPixel / SparkTuning.SparkAimDivisor;
        const int sidewaysLimit = SparkTuning.SparkAccelArcadeRange * subpixelsPerPortPxPerMove;
        const int upAndDownLimit = sidewaysLimit / 2;
        var sidewaysUsedMoreThanTheUpAndDownRange = false;

        for (var seed = 0; seed < 200; seed++)
        {
            var spark = new Spark(TestEntityParams.Create(new Random(seed)), new IntVector2(300, 200), new IntVector2(100, 100));
            Assert.InRange(spark.AccelerationSubpixels.Y, -upAndDownLimit, upAndDownLimit);
            sidewaysUsedMoreThanTheUpAndDownRange |= Math.Abs(spark.AccelerationSubpixels.X) > upAndDownLimit;
        }

        Assert.True(sidewaysUsedMoreThanTheUpAndDownRange);
    }

    [Fact]
    public void Spark_AimsAtThePlayer_WithDistanceProportionalSpeed()
    {
        var playField = CreateField(3);
        var inner = playField.PlayfieldWall.PlayfieldBounds;

        // GOSPEL (RRC11.ASM ENFSHT + the generic mover RRS22.ASM OPB80):
        // OXV = 4 x delta and the mover adds the FULL 16-bit velocity to the
        // position once per FRAME, so a spark covers delta/64 COLUMNS per frame
        // — here 300/64 ≈ 4.7 columns ≈ 4.7 port px... per FRAME, and with the
        // per-axis jitter of (seed & $1F) - 16 columns = ±16 columns = ±64 port
        // px folded into the delta: after 4 frames the X has moved delta/16 for
        // delta ∈ [-(300+64), -(300-60)] → about -15 to -23 px.
        IntVector2 origin = new(inner.X + 300, inner.Y + 100);
        playField.MidWaveSpawners.SparkSpawner.Spawn(origin, new IntVector2(inner.X, inner.Y + 100));
        var spark = playField.PlayfieldEntities.Sparks[^1];
        var start = spark.Position;

        for (var tick = 0; tick < 4; tick++)
            playField.Update(OneTick());

        Assert.InRange(spark.Position.X - start.X, -24, -13);
        // Y had zero aim distance: only the jitter (±64 port px → ±1 px per
        // frame) can have shown.
        Assert.InRange(spark.Position.Y - start.Y, -5, 5);
    }

    [Fact]
    public void Spark_SpriteStartsAtTheEnforcersTopLeftCorner()
    {
        var playField = CreateField(1);
        var inner = playField.PlayfieldWall.PlayfieldBounds;
        IntVector2 enforcer = new(inner.X + 100, inner.Y + 100);

        playField.MidWaveSpawners.SparkSpawner.Spawn(enforcer, new IntVector2(inner.X + 200, inner.Y + 100));
        var box = Assert.Single(playField.PlayfieldEntities.Sparks).GetBounds();

        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.SparkSpriteSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.SparkSpriteSize.Height);
        Assert.Equal(enforcer, new IntVector2(box.Center.X - width / 2, box.Center.Y - height / 2));
    }

    [Fact]
    public void Spark_ClampsAtTheWall_AndDiesOnItsLife_NotAtTheWall()
    {
        var playField = CreateField(1);
        var inner = playField.PlayfieldWall.PlayfieldBounds;

        // ~265 screen px right of the left wall, aimed hard at the wall
        // (vx ≈ -265/53 + jitter = -4..-6 px/tick).
        IntVector2 origin = new(inner.X + 280, inner.Y + 50);
        playField.MidWaveSpawners.SparkSpawner.Spawn(origin, new IntVector2(inner.X + 15, inner.Y + 50));
        var spark = Assert.Single(playField.PlayfieldEntities.Sparks);

        for (var tick = 1; tick <= 250; tick++)
        {
            playField.Update(OneTick());
            if (spark.IsDead())
                break;

            // Never leaves the playfield, even pinned against the wall.
            Assert.True(spark.GetBounds().X >= inner.X, $"tick {tick}: x {spark.GetBounds().X} < {inner.X}");
            Assert.True(spark.GetBounds().Right <= inner.Right,
                $"tick {tick}: right {spark.GetBounds().Right} > {inner.Right}");
        }

        // It died of its ROM life (<= 168 ticks), not of the wall.
        Assert.Equal(EntityLifeState.Dead, spark.LifeState);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    public void Spark_SpriteNeverOverlapsTheWall(int cornerX, int cornerY)
    {
        var playField = CreateField(1);
        var inner = playField.PlayfieldWall.PlayfieldBounds;
        IntVector2 corner = new(inner.X + cornerX * inner.Width, inner.Y + cornerY * inner.Height);
        var enforcerWidth = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EnforcerCollisionSize.Width);
        var enforcerHeight = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EnforcerCollisionSize.Height);
        IntVector2 enforcer = new(corner.X - cornerX * enforcerWidth, corner.Y - cornerY * enforcerHeight);
        playField.MidWaveSpawners.SparkSpawner.Spawn(enforcer, corner);
        var spark = Assert.Single(playField.PlayfieldEntities.Sparks);
        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.SparkSpriteSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.SparkSpriteSize.Height);

        for (var tick = 0; tick <= 250 && !spark.IsDead(); tick++)
        {
            var box = spark.GetBounds();
            Rectangle sprite = new(box.Center.X - width / 2, box.Center.Y - height / 2, width, height);
            Assert.True(inner.Contains(sprite), $"tick {tick}: sprite {sprite} is outside {inner}");
            playField.Update(OneTick());
        }
    }

    [Fact]
    public void Spark_Flicker_CyclesAllFourAnimationFrames_AtFourArcadeFramesPerAnimationFrame()
    {
        // Notes 32: the ROM SPARK process advances OPICT one SPKP entry per
        // beat pass, re-running every 4 arcade frames (NAP 4) → 4-animation-frame flash.
        var playField = CreateField(4);
        var inner = playField.PlayfieldWall.PlayfieldBounds;
        IntVector2 centre = new(inner.X + inner.Width / 2, inner.Y + inner.Height / 2);
        playField.MidWaveSpawners.SparkSpawner.Spawn(centre, new IntVector2(centre.X + 1, centre.Y));
        var spark = playField.PlayfieldEntities.Sparks[^1];

        // 4 fiftieths of a second = 4.8 ticks, so the frame boundary lands on tick 5 of each
        // period on the clock-unit clock (notes §52, §65).
        var period = ArcadeClock.ToPortTicksRoundedUp(SparkTuning.BeatIntervalArcadeFrames);
        Assert.Equal(0, spark.GetAnimationFrameIndex()); // born on SPKP0

        // Each full period advances exactly one frame; four periods wrap to 0.
        for (var frame = 1; frame <= 4; frame++)
        {
            for (var tick = 1; tick < period; tick++)
            {
                playField.Update(OneTick());
                Assert.Equal(frame - 1, spark.GetAnimationFrameIndex()); // stable within a period
            }

            playField.Update(OneTick());
            var expected = frame % TextureSet.SparkAnimationFrameCount;
            Assert.Equal(expected, spark.GetAnimationFrameIndex());
        }
    }

    [Fact]
    public void Spark_Life_Is80To140ArcadeFrames()
    {
        var playField = CreateField(2);
        var inner = playField.PlayfieldWall.PlayfieldBounds;
        IntVector2 centre = new(inner.X + inner.Width / 2, inner.Y + inner.Height / 2);

        for (var seed = 1; seed <= 16; seed++)
        {
            playField.MidWaveSpawners.SparkSpawner.Spawn(centre, new IntVector2(centre.X + 1, centre.Y)); // +1 keeps vx non-zero
            var spark = playField.PlayfieldEntities.Sparks[^1];

            var diedAt = GetTicksToDeath(spark, playField);
            Assert.True(diedAt is not null, $"seed {seed}: spark never died");
            var minTicks = ArcadeClock.ToPortTicks(SparkTuning.SparkLifeMinArcadeFrames);
            var maxTicks = ArcadeClock.ToPortTicks(SparkTuning.SparkLifeMaxArcadeFrames);
            Assert.InRange(diedAt.Value, minTicks, maxTicks);
        }
    }

    /// <summary>
    ///     The ROM gives a spark a CONSTANT per-axis acceleration (PD2/PD4, chosen
    ///     once at spawn and fixed for its life), applied once per move — so the
    ///     velocity changes by the SAME amount every move and the path is a
    ///     PARABOLA. The previous port re-randomised a nudge instead, which was a
    ///     drunken walk.
    /// </summary>
    [Fact]
    public void Spark_VelocityChangesByAConstantAcceleration_EveryMove()
    {
        var playField = CreateField(3);
        var inner = playField.PlayfieldWall.PlayfieldBounds;

        // Well away from the left wall so the X jitter is NOT suppressed, and
        // far enough that the aim dominates the jitter.
        IntVector2 origin = new(inner.X + 320, inner.Y + 200);
        playField.MidWaveSpawners.SparkSpawner.Spawn(origin, new IntVector2(inner.X + 40, inner.Y + 120));
        var spark = playField.PlayfieldEntities.Sparks[^1];

        var beatInterval = ArcadeClock.ToPortTicksRoundedUp(SparkTuning.BeatIntervalArcadeFrames);
        var changes = new List<IntVector2>();
        var previous = spark.VelocitySubpixels;

        for (var move = 0; move < 6; move++)
        {
            for (var tick = 0; tick < beatInterval; tick++)
                playField.Update(OneTick());

            changes.Add(new IntVector2(spark.VelocitySubpixels.X - previous.X, spark.VelocitySubpixels.Y - previous.Y));
            previous = spark.VelocitySubpixels;
        }

        // Every move must apply the SAME delta on each axis: constant acceleration.
        var expected = spark.AccelerationSubpixels;
        Assert.All(changes, c => Assert.Equal(expected, c));

        // ...and it must be the acceleration the spark was built with, i.e. the
        // ROM's (seed & $1F) - 16 range scaled by the fixed-point factor.
        const int subpixelsPerPortPxPerMove = ScreenSize.SubpixelsPerPixel / SparkTuning.SparkAimDivisor;
        const int maxAccelSubpixels = SparkTuning.SparkAccelArcadeRange * subpixelsPerPortPxPerMove;
        Assert.InRange(expected.X, -maxAccelSubpixels, maxAccelSubpixels);
        Assert.InRange(expected.Y, -maxAccelSubpixels, maxAccelSubpixels);
    }

    private static int? GetTicksToDeath(Spark spark, PlayField playField)
    {
        for (var tick = 1; tick <= 400; tick++)
        {
            playField.Update(OneTick());
            if (spark.IsDead())
                return tick;
        }

        return null;
    }

    private static PlayField CreateField(int seed)
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(
            1,
            SpheroidCount: 0,
            MaxEnforcersPerSpheroidX2: 10,
            SpheroidDropDelay: 30)).WithRandom(new Random(seed)).Build();
    }

    private static GameTime OneTick()
    {
        return new GameTime(TimeSpan.Zero, OneTickSpan);
    }
}
