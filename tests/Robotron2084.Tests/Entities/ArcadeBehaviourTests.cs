using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Missiles.CruiseMissiles;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Session.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities;

/// <summary>Pins what the robots and the family decide to do, against the disassembly.</summary>
public sealed class ArcadeBehaviourTests
{
    /// <summary>
    ///     ROM <c>$009E</c>, asked by the hulk, the brain (<c>$1C35</c>), the prog (<c>$1ECC</c>), the tank (<c>$4DAF</c>) and
    ///     the family (<c>$0292</c>): none of them goes into the last column or the last row.
    /// </summary>
    [Fact]
    public void WalkersStayOneColumnAndOneRowShortOfTheRightAndBottomWalls()
    {
        for (var seed = 1; seed <= 6; seed++)
        {
            var playField = new PlayFieldBuilder().WithSeed(seed).WithParameters(new WaveParams(5, MommyCount: 8, DaddyCount: 0,
                MikeyCount: 0, HulkCount: 6, BrainCount: 6, TankCount: 6)).Build();
            var bounds = playField.PlayfieldWall.PlayfieldBounds;
            for (var tick = 0; tick < 1200; tick++)
            {
                playField.Update(new GameTime());
                var entities = playField.PlayfieldEntities;
                IEnumerable<Rectangle> boxes =
                [
                    .. entities.Hulks.Select(hulk => hulk.GetBounds()), .. entities.Brains.Select(brain => brain.GetBounds()),
                    .. entities.Progs.Select(prog => prog.GetBounds()), .. entities.Tanks.Select(tank => tank.GetBounds())
                ];
                Assert.All(boxes, box => Assert.True(WallLimits.IsClearOfWall(bounds, box), $"seed {seed}, tick {tick}: {box} in {bounds}"));
            }
        }
    }

    /// <summary>
    ///     ROM <c>$1294</c> to <c>$12C4</c>: the arcade takes a 64th off a spheroid's speed sideways, and half as much, a 128th,
    ///     off its speed up and down.
    /// </summary>
    [Fact]
    public void ASpheroidLosesTwiceAsMuchSpeedSidewaysAsUpAndDown()
    {
        Assert.Equal(0x100 - 5, Spheroid.GetClampedAndDampedVelocity(0x100, 0x100, Spheroid.DampingSidewaysPer256));
        Assert.Equal(0x200 - 5, Spheroid.GetClampedAndDampedVelocity(0x200, 0x200, Spheroid.DampingUpAndDownPer256));
    }

    /// <summary>
    ///     ROM <c>$1209</c>: after a drop the spheroid picks a new countdown and counts it down in the same beat, so a countdown
    ///     of 1 drops the next enforcer at once. After the last it escapes, also at once (<c>$1207</c>).
    /// </summary>
    [Fact]
    public void ASpheroidWithTheShortestCountdown_DropsAllItsEnforcersInOneBeat_AndEscapes()
    {
        var mostDrops = 0;
        for (var seed = 1; seed <= 20; seed++)
        {
            var playField = CreateLiveField();
            var spheroid = new Spheroid(TestEntityParams.Create(new Random(seed)), GetMiddle(playField), 10, 4);
            for (var tick = 0; tick < 200 && playField.PlayfieldEntities.Enforcers.CountAlive() == 0; tick++)
            {
                Assert.False(spheroid.IsEscaping);
                spheroid.Update(new GameTime(), playField);
            }

            Assert.True(spheroid.IsEscaping);
            mostDrops = Math.Max(mostDrops, playField.PlayfieldEntities.Enforcers.CountAlive());
        }

        Assert.Equal(5, mostDrops);
    }

    /// <summary>ROM <c>$4C4E</c>: the same for a quark, whose shortest countdown is also 1 (<c>$4C24</c>).</summary>
    [Fact]
    public void AQuarkWithTheShortestCountdown_DropsAllItsTanksInOneBeat()
    {
        var mostDrops = 0;
        for (var seed = 1; seed <= 20; seed++)
        {
            var playField = CreateLiveField();
            var quark = new Quark(TestEntityParams.Create(new Random(seed)), GetMiddle(playField), new QuarkWaveParams(10, 1));
            UpdateUntilItDropsATank(quark, playField);

            var drops = playField.PlayfieldEntities.Tanks.CountAlive();
            for (var tick = 0; tick < 200; tick++)
                quark.Update(new GameTime(), playField);

            Assert.Equal(drops, playField.PlayfieldEntities.Tanks.CountAlive());
            mostDrops = Math.Max(mostDrops, drops);
        }

        Assert.True(mostDrops > 1, "no quark had more than one tank");
    }

    /// <summary>
    ///     ROM <c>$4DB6</c> and <c>$4DBE</c>: the treads turn when the tank takes its step. A step into the wall is not taken, and
    ///     the treads stay as they are. ROM <c>$4E11</c>: every step goes left or right.
    /// </summary>
    [Fact]
    public void ATanksTreadsTurnOnlyWhenItSteps_AndEveryStepGoesSideways()
    {
        var steps = 0;
        var stops = 0;
        for (var seed = 1; seed <= 20; seed++)
        {
            var (playField, tank) = CreateTankNextToTheWall(seed);
            var ticksPerStep = GetTicksPerStep(tank, playField);
            steps += ticksPerStep.Count;
            stops += ticksPerStep.Count(ticks => ticks > 3);
        }

        Assert.True(steps > 0 && stops > 0, $"{steps} steps and {stops} stops at a wall");
    }

    /// <summary>
    ///     ROM <c>$4CE4</c>: a tank a quark drops fires its first shot after this wave's gap between shots. ROM <c>$4D51</c>: one
    ///     that starts the wave waits up to 31 beats more.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyATankThatStartsTheWaveWaitsARandomTimeMoreForItsFirstShot(bool startsTheWave)
    {
        const int FireIntervalBeats = 20;
        HashSet<int> waits = [];
        for (var seed = 1; seed <= 40; seed++)
        {
            var playField = CreateLiveField();
            var tank = new Tank(TestEntityParams.Create(new Random(seed)), GetMiddle(playField), FireIntervalBeats, startsTheWave);
            waits.Add(GetTicksToFirstShot(tank, playField));
        }

        if (startsTheWave)
            Assert.True(waits.Count > 10, $"only {waits.Count} different waits");
        else
            Assert.Single(waits);
    }

    /// <summary>ROM <c>$042A</c>: the walk down and to the left shows pictures 1, 2, 1 and 3 of the walk to the left.</summary>
    [Fact]
    public void AFamilyMemberWalkingDownLeft_ShowsTheThirdPictureOnTheLastStep()
    {
        var downLeft = FamilyMember.GetDirectionBlock(Direction8.DownLeft);

        Assert.Equal([0, 1, 0, 2], Enumerable.Range(0, FamilyMember.SubStepsPerDirection)
            .Select(step => FamilyMember.GetWalkAnimationFrameIndex(downLeft, step)));
    }

    /// <summary>
    ///     ROM <c>$2084</c> and <c>$2099</c>: a cruise missile aims from 6 short of the player to 9 past, in columns and in rows.
    ///     So one 9 past the player can still turn away, and one 10 past never does.
    /// </summary>
    [Theory]
    [InlineData(9, true)]
    [InlineData(10, false)]
    public void ACruiseMissileCanOnlyTurnAwayFromAPlayerLessThanTenColumnsOrRowsBack(int distance, bool canTurnAway)
    {
        var turnedRight = false;
        var turnedDown = false;
        for (var seed = 1; seed <= 1000; seed++)
        {
            var playField = CreateLiveField();
            var start = playField.Player.Position + new IntVector2(ScreenSize.ToPortPixelsFromColumns(distance),
                ScreenSize.ToPortPixelsFromArcadePixels(distance));
            var cruiseMissile = new CruiseMissile(TestEntityParams.Create(new Random(seed)), start, playField.Player.Position);
            cruiseMissile.Update(new GameTime(), playField);
            turnedRight |= cruiseMissile.Velocity.X > 0;
            turnedDown |= cruiseMissile.Velocity.Y > 0;
        }

        Assert.Equal(canTurnAway, turnedRight);
        Assert.Equal(canTurnAway, turnedDown);
    }

    /// <summary>
    ///     ROM <c>$1CC2</c>: the brain puts who it has caught on the side they are on already, 8 columns to the right of it, or
    ///     just clear of it on the left. When there is no room there (<c>$1CCF</c>, <c>$1CDE</c>) it uses the other side.
    /// </summary>
    [Theory]
    [InlineData(60, 1, true)]
    [InlineData(60, 0, false)]
    [InlineData(60, -1, false)]
    [InlineData(1, 0, true)]
    [InlineData(131, 1, false)]
    public void ABrainPutsItsCatchOnTheSideTheyAreOnAlready(int brainColumn, int columnsToVictim, bool goesOnRight)
    {
        var bounds = PlayFieldBuilder.DefaultBounds;
        IntVector2 brainSpot = new(bounds.X + ScreenSize.ToPortPixelsFromColumns(brainColumn), bounds.Y + 100);
        var brain = new Brain(TestEntityParams.Create(new Random(1)), brainSpot, new BrainWaveParams(5, 40), FamilyList.FirstSlot);
        var mommy = new FamilyMember(TestEntityParams.Create(new Random(2)),
            brainSpot + new IntVector2(ScreenSize.ToPortPixelsFromColumns(columnsToVictim), 0), FamilyMemberKind.Mommy);

        brain.BeginReprogramming(mommy, bounds);

        var expected = brainSpot.X - mommy.GetBounds().Width - ScreenSize.ToPortPixelsFromColumns(1);
        if (goesOnRight)
            expected = brainSpot.X + ScreenSize.ToPortPixelsFromColumns(8);
        Assert.Equal(expected, mommy.Position.X);
    }

    /// <summary>
    ///     ROM <c>$1D39</c> and <c>$1D60</c>: the shake goes 0 to 7 rows down, then 0 to 7 rows up, and stops at row <c>$DC</c>
    ///     (<c>$1D3D</c>), 15 rows from the wall.
    /// </summary>
    [Theory]
    [InlineData(100, 100 + 2 - 7, 100 + 2 + 7)]
    [InlineData(-17, -15 - 7, -15)]
    public void TheShakeIsUpToSevenRowsEitherWay_AndStopsAboveTheBottomWall(int brainRow, int highestRow, int lowestRow)
    {
        var playField = CreateLiveField();
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        playField.Player.MoveTo(new IntVector2(bounds.X, bounds.Y));
        var edge = brainRow < 0 ? bounds.Bottom : bounds.Y;
        IntVector2 brainSpot = new(bounds.X + 200, edge + ScreenSize.ToPortPixelsFromArcadePixels(brainRow));
        HashSet<int> rows = [];
        for (var seed = 1; seed <= 10; seed++)
        {
            var brain = new Brain(TestEntityParams.Create(new Random(seed)), brainSpot, new BrainWaveParams(5, 40), FamilyList.FirstSlot);
            var mommy = new FamilyMember(TestEntityParams.Create(new Random(2)), brainSpot, FamilyMemberKind.Mommy);
            brain.BeginReprogramming(mommy, bounds);
            while (brain.IsReprogramming())
            {
                rows.Add((mommy.Position.Y - edge) / ScreenSize.ToPortPixelsFromArcadePixels(1));
                brain.Update(new GameTime(), playField);
            }
        }

        Assert.Equal(highestRow, rows.Min());
        Assert.Equal(lowestRow, rows.Max());
    }

    /// <summary>ROM <c>$2C4A</c>, the last byte of the grunts' row in the wave table: they are at their fastest on wave 40, the last in every table.</summary>
    [Fact]
    public void OnTheArcadesWave40AGruntWaitsUpTo3BeatsInEveryWaveTable()
    {
        Assert.Equal(3, WaveTables.GetClassic().Waves[^1].GruntMoveDelay);
        Assert.Equal(3, WaveTables.GetExtended(GameMode.OnePlayer).Waves[^1].GruntMoveDelay);
        Assert.Equal(3, WaveTables.GetExtended(GameMode.TwoPlayerSimultaneous).Waves[^1].GruntMoveDelay);
    }

    private static void UpdateUntilItDropsATank(Quark quark, PlayField playField)
    {
        for (var tick = 0; tick < 200 && playField.PlayfieldEntities.Tanks.CountAlive() == 0; tick++)
            quark.Update(new GameTime(), playField);
    }

    /// <summary>Makes a tank near the right wall, with the player standing against that wall, so that a tank heading for them walks into it.</summary>
    private static (PlayField PlayField, Tank Tank) CreateTankNextToTheWall(int seed)
    {
        var playField = CreateLiveField();
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        var tankWidth = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TankCollisionSize.Width);
        var lastTankX = bounds.Right - tankWidth - ScreenSize.ToPortPixelsFromColumns(1);
        var tank = new Tank(TestEntityParams.Create(new Random(seed)), new IntVector2(lastTankX, bounds.Y + 100), 200, true);
        playField.Player.MoveTo(new IntVector2(bounds.Right - playField.Player.GetBounds().Width, bounds.Y + 100));
        return (playField, tank);
    }

    /// <summary>Moves a tank for ten seconds, checks each of its steps, and gets how many ticks each one took to come.</summary>
    private static List<int> GetTicksPerStep(Tank tank, PlayField playField)
    {
        List<int> ticksPerStep = [];
        var ticksSinceStep = 0;
        for (var tick = 0; tick < 600; tick++)
        {
            var position = tank.Position;
            var treads = tank.TreadFrameIndex;
            tank.Update(new GameTime(), playField);

            Assert.Equal(tank.Position != position, tank.TreadFrameIndex != treads);
            ticksSinceStep++;
            if (tank.Position == position)
                continue;

            Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(1), Math.Abs(tank.Position.X - position.X));
            ticksPerStep.Add(ticksSinceStep);
            ticksSinceStep = 0;
        }

        return ticksPerStep;
    }

    /// <summary>Gets how many ticks a tank takes to fire once it has finished growing.</summary>
    private static int GetTicksToFirstShot(Tank tank, PlayField playField)
    {
        while (tank.IsGrowing())
            tank.Update(new GameTime(), playField);

        var ticks = 0;
        for (; ticks < 400 && playField.PlayfieldEntities.TankShells.Count == 0; ticks++)
            tank.Update(new GameTime(), playField);

        return ticks;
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
}
