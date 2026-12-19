using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Entities.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Walls;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tests.Playfield.Walls;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield.Spawning;

/// <summary>
///     The doorway strategy holds back the robots the wave's reserve counts say, and lets them in through each door the
///     playfield hands over, a batch a door (port only; notes §157).
/// </summary>
public sealed class ReserveDoorwaySpawnStrategyTests
{
    private const int GruntMoveDelay = 15;
    private const int TicksLimit = 2_000;

    private static readonly WaveParams MixedWave = new(2, Openings: 1, GruntReserveCount: 6, SpheroidReserveCount: 2,
        QuarkReserveCount: 2, TankReserveCount: 1, BerzerkRobotReserveCount: 1);

    [Fact]
    public void HoldsBackWhatTheWavesReserveCountsSay_AndLetsThemAllIn_ButNotTheRobotsTheWaveStartsWith()
    {
        var waveParams = new WaveParams(2, GruntCount: 10, HulkCount: 3, BrainCount: 5, Openings: 1, GruntReserveCount: 4,
            SpheroidReserveCount: 1, QuarkReserveCount: 2, TankReserveCount: 1, BerzerkRobotReserveCount: 3);
        var playField = CreateEmptyField();
        var strategy = CreateStrategy(playField, waveParams, 1, new RecordingDoorwayEvents());

        Assert.Equal(11, strategy.CountRobotsWaiting());
        Assert.Equal(4, strategy.CountRobotsWaiting(EnemyKind.Grunt));
        Assert.Equal(1, strategy.CountRobotsWaiting(EnemyKind.Tank));
        Assert.Equal(0, strategy.CountRobotsWaiting(EnemyKind.Hulk));
        Assert.Equal(0, strategy.CountRobotsWaiting(EnemyKind.Brain));

        strategy.Admit(CreateDoor(playField, WallDoorSide.North));
        strategy.Admit(CreateDoor(playField, WallDoorSide.South));
        for (var tick = 0; tick < TicksLimit; tick++)
            strategy.Update();

        Assert.Equal(0, strategy.CountRobotsWaiting());
        Assert.Equal(4, playField.PlayfieldEntities.Grunts.CountAlive());
        Assert.Equal(0, playField.PlayfieldEntities.Brains.CountAlive());
        Assert.Equal(1, playField.PlayfieldEntities.Spheroids.CountAlive());
        Assert.Equal(2, playField.PlayfieldEntities.Quarks.CountAlive());
        Assert.Equal(1, playField.PlayfieldEntities.Tanks.CountAlive());
        Assert.Equal(3, playField.PlayfieldEntities.BerzerkRobots.CountAlive());
        Assert.Equal(0, playField.PlayfieldEntities.Hulks.CountAlive());
    }

    [Fact]
    public void AWaveWithNoReserve_HoldsNothingBack()
    {
        var strategy = CreateStrategy(CreateEmptyField(), new WaveParams(2, GruntCount: 10, BrainCount: 2, Openings: 1), 1,
            new RecordingDoorwayEvents());

        Assert.Equal(0, strategy.CountRobotsWaiting());
    }

    [Fact]
    public void ARobotADoorHasTaken_IsStillWaiting_UntilItHasComeThrough()
    {
        var playField = CreateEmptyField();
        var doorwayEvents = new RecordingDoorwayEvents();
        var strategy = CreateStrategy(playField, new WaveParams(2, Openings: 1, GruntReserveCount: 20), 1, doorwayEvents);

        strategy.Admit(CreateDoor(playField, WallDoorSide.North));

        Assert.Equal(20, strategy.CountRobotsWaiting());
        Assert.Equal(20, strategy.CountRobotsWaiting(EnemyKind.Grunt));

        for (var tick = 0; tick < TicksLimit && doorwayEvents.FinishedDoors.Count == 0; tick++)
        {
            strategy.Update();
            Assert.Equal(20, strategy.CountRobotsWaiting() + playField.PlayfieldEntities.Grunts.Count);
        }

        Assert.Equal(20 - DoorwayTuning.RobotsPerDoor, strategy.CountRobotsWaiting());
    }

    [Fact]
    public void ADoorTakesAsManyRobotsAsTheWaveSaysComeThroughADoor()
    {
        var playField = CreateEmptyField();
        var doorwayEvents = new RecordingDoorwayEvents();
        var strategy = CreateStrategy(playField, new WaveParams(2, Openings: 1, GruntReserveCount: 20, RobotsPerDoor: 5), 1, doorwayEvents);

        strategy.Admit(CreateDoor(playField, WallDoorSide.East));
        for (var tick = 0; tick < TicksLimit && doorwayEvents.FinishedDoors.Count == 0; tick++)
            strategy.Update();

        Assert.Equal(5, playField.PlayfieldEntities.Grunts.Count);
        Assert.Equal(15, strategy.CountRobotsWaiting());
    }

    [Theory]
    [InlineData(WallDoorSide.North)]
    [InlineData(WallDoorSide.South)]
    [InlineData(WallDoorSide.East)]
    [InlineData(WallDoorSide.West)]
    public void LetsTheWholeBatchThrough_ThenAnnouncesTheDoorwayFinished_Once(WallDoorSide side)
    {
        var playField = CreateEmptyField();
        var doorwayEvents = new RecordingDoorwayEvents();
        var strategy = CreateStrategy(playField, MixedWave, 3, doorwayEvents);
        var door = CreateDoor(playField, side);

        strategy.Admit(door);
        for (var tick = 0; tick < TicksLimit && doorwayEvents.FinishedDoors.Count == 0; tick++)
            strategy.Update();

        Assert.Equal([door], doorwayEvents.FinishedDoors);
        Assert.Equal(DoorwayTuning.RobotsPerDoor, playField.PlayfieldEntities.CountAliveEnemiesWhoMustDie());
        Assert.True(playField.PlayfieldEntities.Grunts.CountAlive() <= MixedWave.GruntReserveCount);
        Assert.True(playField.PlayfieldEntities.Spheroids.CountAlive() <= MixedWave.SpheroidReserveCount);

        for (var tick = 0; tick < TicksLimit; tick++)
            strategy.Update();

        Assert.Single(doorwayEvents.FinishedDoors);
    }

    [Fact]
    public void ADoorOpenedWhenNothingIsHeldBack_LetsNothingThrough_AndIsFinishedAtOnce()
    {
        var playField = CreateEmptyField();
        var doorwayEvents = new RecordingDoorwayEvents();
        var strategy = CreateStrategy(playField, new WaveParams(2, Openings: 1), 1, doorwayEvents);
        var door = CreateDoor(playField, WallDoorSide.West);

        strategy.Admit(door);
        strategy.Update();

        Assert.Equal([door], doorwayEvents.FinishedDoors);
        Assert.Equal(0, playField.PlayfieldEntities.CountAliveEnemiesWhoMustDie());
    }

    [Fact]
    public void LetsNothingThrough_UntilItIsHandedADoor()
    {
        var playField = CreateEmptyField();
        var strategy = CreateStrategy(playField, MixedWave, 1, new RecordingDoorwayEvents());

        for (var tick = 0; tick < TicksLimit; tick++)
            strategy.Update();

        Assert.Equal(0, playField.PlayfieldEntities.CountAliveEnemiesWhoMustDie());
    }

    [Fact]
    public void TheRowsComeTheirWaitApart_TheFirstAfterOneWait()
    {
        var playField = CreateEmptyField();
        var strategy = CreateStrategy(playField, new WaveParams(2, Openings: 1, GruntReserveCount: 12), 1, new RecordingDoorwayEvents());
        strategy.Admit(CreateDoor(playField, WallDoorSide.North));
        var rowTicks = new List<int>();

        for (var tick = 1; tick <= TicksLimit; tick++)
        {
            var countBefore = playField.PlayfieldEntities.Grunts.Count;
            strategy.Update();
            if (playField.PlayfieldEntities.Grunts.Count > countBefore)
                rowTicks.Add(tick);
        }

        Assert.True(rowTicks.Count > 1);
        Assert.Equal(DoorwayTuning.TicksBetweenRows, rowTicks[0]);
        Assert.All(rowTicks.Zip(rowTicks.Skip(1)), pair => Assert.Equal(DoorwayTuning.TicksBetweenRows, pair.Second - pair.First));
    }

    [Theory]
    [InlineData(WallDoorSide.North)]
    [InlineData(WallDoorSide.South)]
    [InlineData(WallDoorSide.East)]
    [InlineData(WallDoorSide.West)]
    public void EveryRobotComesInInsideThePlayfield_InTheOpening(WallDoorSide side)
    {
        for (var seed = 1; seed <= 10; seed++)
        {
            var playField = CreateEmptyField();
            var strategy = CreateStrategy(playField, MixedWave, seed, new RecordingDoorwayEvents());
            var door = CreateDoor(playField, side);
            strategy.Admit(door);

            for (var tick = 0; tick < TicksLimit; tick++)
                strategy.Update();

            var bounds = playField.GetPlayfieldBounds();
            Rectangle[] robots = [.. EnemyKinds.All.SelectMany(kind => playField.PlayfieldEntities.GetEntities(kind.Kind)).Select(robot => robot.GetBounds())];
            Assert.Equal(DoorwayTuning.RobotsPerDoor, robots.Length);
            Assert.All(robots, robot => Assert.True(bounds.Contains(robot), $"{robot} is outside {bounds}"));
            Assert.All(robots, robot => Assert.True(IsInOpening(robot, door), $"{robot} is not in the opening"));
        }
    }

    [Fact]
    public void AGruntThroughADoor_StartsAtTheWavesSlowest()
    {
        var playField = CreateEmptyField();
        var strategy = CreateStrategy(playField, new WaveParams(2, Openings: 1, GruntReserveCount: 6), 1, new RecordingDoorwayEvents());
        strategy.Admit(CreateDoor(playField, WallDoorSide.West));

        for (var tick = 0; tick < TicksLimit; tick++)
            strategy.Update();

        Assert.Equal(6, playField.PlayfieldEntities.Grunts.Count);
        Assert.All(playField.PlayfieldEntities.Grunts, grunt => Assert.Equal(GruntMoveDelay, grunt.MoveIntervalMaxBeats));
    }

    private static bool IsInOpening(Rectangle robot, WallDoor door)
    {
        var firstAlong = robot.Top;
        var lastAlong = robot.Bottom;
        if (door.Side is WallDoorSide.North or WallDoorSide.South)
        {
            firstAlong = robot.Left;
            lastAlong = robot.Right;
        }

        var middleAlong = (firstAlong + lastAlong) / 2;
        return middleAlong >= door.Centre - (door.GapLength / 2) && middleAlong <= door.Centre + (door.GapLength / 2);
    }

    private static PlayField CreateEmptyField()
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(2, GruntMoveDelay: GruntMoveDelay)).Build();
    }

    private static ReserveDoorwaySpawnStrategy CreateStrategy(PlayField playField, WaveParams waveParams, int seed,
        RecordingDoorwayEvents doorwayEvents)
    {
        return new ReserveDoorwaySpawnStrategy(playField, waveParams, new Random(seed), doorwayEvents);
    }

    private static WallDoor CreateDoor(PlayField playField, WallDoorSide side)
    {
        var bounds = playField.GetPlayfieldBounds();
        var centre = bounds.Center.Y;
        if (side is WallDoorSide.North or WallDoorSide.South)
            centre = bounds.Center.X;

        return new WallDoor(side, centre, ScreenSize.ToPortPixelsFromArcadePixels(WallDoorTuning.GapArcadePixels), new RecordingWallDoorEvents());
    }
}
