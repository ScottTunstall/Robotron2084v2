using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Enforcers;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Missiles.CruiseMissiles;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities;

/// <summary>
///     How fast things move and how often they act, against the ROM. Its object mover (<c>$DCFF</c> and <c>$DD90</c>)
///     adds a speed to a position once a frame, in 256ths of a column sideways and of a row up and down. Its task loop
///     (<c>$D1DA</c>) runs a routine that sleeps n frames exactly n frames later. The brain, the family, the player and the
///     tank shell have tests of their own.
/// </summary>
public sealed class ArcadeMovementSpeedTests
{
    private const int TicksInTenArcadeFrames = 12;

    /// <summary>The ticks of the beats of something that beats every 2 arcade frames, and has its first beat at once.</summary>
    private static readonly int[] TwoFrameBeatTicksStartingAtOnce = [1, 3, 5, 8, 10, 12, 15];

    /// <summary>The ticks that a wait of 3 arcade frames (3.6 ticks) ends on.</summary>
    private static readonly int[] ThreeFrameBeatTicks = [4, 8, 11, 15, 18, 22];

    /// <summary>ROM <c>$1222</c>: an escaping spheroid's speed is <c>$0100</c> sideways, a whole column a frame.</summary>
    [Fact]
    public void AnEscapingSpheroid_GoesOneColumnAFrame()
    {
        var bounds = PlayFieldBuilder.DefaultBounds;
        for (var seed = 1; seed <= 40; seed++)
        {
            var playField = CreateLiveField();
            var spheroid = new Spheroid(TestEntityParams.Create(new Random(seed)), GetMiddle(playField), 1, 3);
            UpdateUntilItEscapes(spheroid, playField);
            var start = spheroid.Position;
            if (start.X < bounds.X + 150 || start.X > bounds.Right - 150)
                continue;

            Run(TicksInTenArcadeFrames, () => spheroid.Update(new GameTime(), playField));

            Assert.Equal(ScreenSize.ToPortPixelsFromColumns(10), Math.Abs(spheroid.Position.X - start.X));
            Assert.Equal(start.Y, spheroid.Position.Y);
            return;
        }

        Assert.Fail("no seed started its escape away from the side walls");
    }

    /// <summary>
    ///     ROM <c>$1279</c>: the top speeds, <c>$0100</c> of a column and <c>$0200</c> of a row, are both 2 arcade pixels
    ///     a frame.
    /// </summary>
    [Fact]
    public void ASpheroidsTopSpeed_IsTheSameSidewaysAndUpAndDown()
    {
        var topStep = ScreenSize.ToPortPixelsFromArcadePixels(2);
        var fastest = IntVector2.Zero;
        for (var seed = 1; seed <= 10; seed++)
        {
            var playField = CreateLiveField();
            var spheroid = new Spheroid(TestEntityParams.Create(new Random(seed)), GetMiddle(playField), 1, 200);
            var previous = spheroid.Position;
            for (var tick = 0; tick < 600; tick++)
            {
                spheroid.Update(new GameTime(), playField);
                fastest = new IntVector2(
                    Math.Max(fastest.X, Math.Abs(spheroid.Position.X - previous.X)),
                    Math.Max(fastest.Y, Math.Abs(spheroid.Position.Y - previous.Y)));
                previous = spheroid.Position;
            }
        }

        Assert.Equal(new IntVector2(topStep, topStep), fastest);
    }

    /// <summary>
    ///     ROM <c>$13B5</c>: an enforcer's speed is twice the gap to the spot it heads for, in 256ths, so it covers a
    ///     128th of the gap a frame.
    /// </summary>
    [Fact]
    public void AnEnforcer_CoversA128thOfTheGapAFrame()
    {
        var playField = CreateLiveField();
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        playField.Player.MoveTo(new IntVector2(bounds.X + 380, bounds.Y + 100));
        var enforcer = new Enforcer(TestEntityParams.Create(new Random(5)), new IntVector2(bounds.X, bounds.Y + 100), 200);
        var start = enforcer.Position;

        // It picks its first spot once it has grown: from 16 columns left of the player to 15 right ($13BD to $13C0).
        for (var tick = 0; tick < 200 && enforcer.Position == start; tick++)
            enforcer.Update(new GameTime(), playField);

        var from = enforcer.Position;
        Run(TicksInTenArcadeFrames, () => enforcer.Update(new GameTime(), playField));

        const int GapToThePlayer = 380;
        var nearestGap = GapToThePlayer - ScreenSize.ToPortPixelsFromColumns(16);
        var furthestGap = GapToThePlayer + ScreenSize.ToPortPixelsFromColumns(15);
        Assert.InRange(enforcer.Position.X - from.X, (nearestGap * 10 / 128) - 1, (furthestGap * 10 / 128) + 1);
    }

    /// <summary>ROM <c>$3279</c> and <c>$32AD</c>: a laser goes 3 columns or 6 rows, which are 6 arcade pixels, a frame.</summary>
    [Theory]
    [InlineData(Direction8.Right, 1, 0)]
    [InlineData(Direction8.Up, 0, -1)]
    [InlineData(Direction8.DownLeft, -1, 1)]
    public void ALaser_GoesSixArcadePixelsAFrame(Direction8 direction, int signX, int signY)
    {
        var playField = CreateLiveField();
        var laser = new PlayerLaser(TestEntityParams.Create(new Random(1)), GetMiddle(playField), direction);
        laser.Update(new GameTime(), playField); // its first move is at once, so the count starts after it
        var start = laser.Position;

        Run(TicksInTenArcadeFrames, () => laser.Update(new GameTime(), playField));

        var distance = ScreenSize.ToPortPixelsFromArcadePixels(60);
        Assert.Equal(start + new IntVector2(signX * distance, signY * distance), laser.Position);
    }

    /// <summary>ROM <c>$20BF</c>: a cruise missile sleeps 2 frames, and makes two moves each time it wakes.</summary>
    [Fact]
    public void ACruiseMissile_MovesTwiceEveryTwoFrames()
    {
        var playField = CreateLiveField();
        var middle = GetMiddle(playField);
        var cruiseMissile = new CruiseMissile(TestEntityParams.Create(new Random(1)), middle, middle + new IntVector2(100, 0));

        Assert.Equal(TwoFrameBeatTicksStartingAtOnce, GetTicksOfChanges(TwoFrameBeatTicksStartingAtOnce[^1], () => cruiseMissile.Update(new GameTime(), playField),
            () => cruiseMissile.Position));
    }

    /// <summary>ROM <c>$4DEA</c>: a tank sleeps for <c>$EF</c>, which is always 2 frames (<c>$2FBB</c>).</summary>
    [Fact]
    public void ATank_TakesAStepEveryTwoFrames()
    {
        var playField = CreateLiveField();
        var tank = new Tank(TestEntityParams.Create(new Random(1)), GetMiddle(playField), 200, true);
        while (tank.IsGrowing())
            tank.Update(new GameTime(), playField);

        var ticks = GetTicksOfChanges(60, () => tank.Update(new GameTime(), playField), () => tank.TreadFrameIndex);

        // 2 frames are 2.4 ticks, so 5 beats are 12 ticks.
        Assert.Equal(12, ticks[5] - ticks[0]);
        Assert.Equal(12, ticks[10] - ticks[5]);
    }

    /// <summary>ROM <c>$11D3</c>: a spheroid changes its speed and its picture every 2 frames.</summary>
    [Fact]
    public void ASpheroid_ActsEveryTwoFrames()
    {
        var playField = CreateLiveField();
        var spheroid = new Spheroid(TestEntityParams.Create(new Random(1)), GetMiddle(playField), 1, 200);

        Assert.Equal(TwoFrameBeatTicksStartingAtOnce, GetTicksOfChanges(TwoFrameBeatTicksStartingAtOnce[^1], () => spheroid.Update(new GameTime(), playField),
            () => spheroid.AnimationFrameIndex));
    }

    /// <summary>ROM <c>$4C1C</c> and <c>$13AD</c>: a quark and an enforcer act every 3 frames.</summary>
    [Fact]
    public void AQuarkAndAnEnforcer_ActEveryThreeFrames()
    {
        Assert.Equal(3, QuarkTuning.BeatIntervalArcadeFrames);
        Assert.Equal(3, EnforcerTuning.BeatIntervalArcadeFrames);

        var timer = new ArcadeFrameTimer();
        List<int> ticks = [];
        for (var tick = 1; tick <= ThreeFrameBeatTicks[^1]; tick++)
            if (timer.Tick(QuarkTuning.BeatIntervalArcadeFrames))
                ticks.Add(tick);

        Assert.Equal(ThreeFrameBeatTicks, ticks);
    }

    private static void UpdateUntilItEscapes(Spheroid spheroid, PlayField playField)
    {
        for (var tick = 0; tick < 4000 && !spheroid.IsEscaping; tick++)
            spheroid.Update(new GameTime(), playField);

        Assert.True(spheroid.IsEscaping);
    }

    private static PlayField CreateLiveField()
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(1)).WithSeed(1).Build();
        playField.SkipWaveStart();
        return playField;
    }

    private static IntVector2 GetMiddle(PlayField playField)
    {
        var centre = playField.PlayfieldWall.PlayfieldBounds.Center;
        return new IntVector2(centre.X, centre.Y);
    }

    /// <summary>Runs something for a number of ticks, and lists the ticks on which a value of it changed.</summary>
    private static List<int> GetTicksOfChanges<T>(int tickCount, Action update, Func<T> getValue)
    {
        List<int> ticks = [];
        for (var tick = 1; tick <= tickCount; tick++)
        {
            var before = getValue();
            update();
            if (!EqualityComparer<T>.Default.Equals(before, getValue()))
                ticks.Add(tick);
        }

        return ticks;
    }

    private static void Run(int tickCount, Action update)
    {
        for (var tick = 0; tick < tickCount; tick++)
            update();
    }
}
