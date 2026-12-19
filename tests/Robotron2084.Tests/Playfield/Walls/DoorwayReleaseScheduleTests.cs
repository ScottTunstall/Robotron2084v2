using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Playfield.Walls;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Session;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield.Walls;

/// <summary>When the robots a wave holds back come in through the doors, and through which walls (port only; notes §157).</summary>
public sealed class DoorwayReleaseScheduleTests
{
    private static readonly Rectangle Playfield = new(40, 40, 600, 320);

    [Fact]
    public void AReleaseIsDueOnlyOnceTheEnemiesWhoMustDieAreDownToANumberPickedFromTheFewestToTheMost()
    {
        var mostDueAt = new List<int>();
        for (var seed = 1; seed <= 40; seed++)
        {
            var schedule = new DoorwayReleaseSchedule(Playfield, new Random(seed), 1);

            Assert.True(schedule.IsReleaseDue(DoorwayTuning.FewestEnemiesWhoMustDieLeftForRelease, 10, 0));
            Assert.False(schedule.IsReleaseDue(DoorwayTuning.MostEnemiesWhoMustDieLeftForRelease + 1, 10, 0));
            mostDueAt.Add(Enumerable.Range(0, 20).Last(enemies => schedule.IsReleaseDue(enemies, 10, 0)));
        }

        Assert.Equal(DoorwayTuning.FewestEnemiesWhoMustDieLeftForRelease, mostDueAt.Min());
        Assert.Equal(DoorwayTuning.MostEnemiesWhoMustDieLeftForRelease, mostDueAt.Max());
    }

    [Fact]
    public void NoReleaseIsDue_WithNothingHeldBack_OrADoorNotShut_OrNoDoorsInTheWave()
    {
        var schedule = new DoorwayReleaseSchedule(Playfield, new Random(1), 1);

        Assert.False(schedule.IsReleaseDue(0, 0, 0));
        Assert.False(schedule.IsReleaseDue(0, 10, 1));
        Assert.False(new DoorwayReleaseSchedule(Playfield, new Random(1), 0).IsReleaseDue(0, 10, 0));
    }

    [Fact]
    public void RecordRelease_PicksANewNumberOfEnemiesWhoMustDie()
    {
        var schedule = new DoorwayReleaseSchedule(Playfield, new ScriptedRandom(0, 5), 1);
        Assert.False(schedule.IsReleaseDue(DoorwayTuning.FewestEnemiesWhoMustDieLeftForRelease + 1, 10, 0));

        schedule.RecordRelease();

        Assert.True(schedule.IsReleaseDue(DoorwayTuning.MostEnemiesWhoMustDieLeftForRelease, 10, 0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void GetSidesToOpen_GivesAsManyDifferentWallsAsARelease_PickedAtRandom(int doorsPerRelease)
    {
        var sidesSeen = new HashSet<WallDoorSide>();
        for (var seed = 1; seed <= 20; seed++)
        {
            var sides = new DoorwayReleaseSchedule(Playfield, new Random(seed), doorsPerRelease).GetSidesToOpen(PlayersInTheMiddle());

            Assert.Equal(doorsPerRelease, sides.Count);
            Assert.Equal(doorsPerRelease, sides.Distinct().Count());
            sidesSeen.UnionWith(sides);
        }

        Assert.Equal(4, sidesSeen.Count);
    }

    [Fact]
    public void GetSidesToOpen_NeverGivesAWallALivingPlayerIsNear_SoFewerOpenWhenFewerAreClear()
    {
        PlayerList players = [CreatePlayer(new IntVector2(Playfield.X + 4, Playfield.Y + 4))];
        for (var seed = 1; seed <= 20; seed++)
        {
            var sides = new DoorwayReleaseSchedule(Playfield, new Random(seed), 4).GetSidesToOpen(players);

            Assert.Equal([WallDoorSide.South, WallDoorSide.East], sides.Order().ToArray());
        }
    }

    [Fact]
    public void GetSidesToOpen_GivesNone_WhenAPlayerIsNearEveryWall()
    {
        PlayerList players =
        [
            CreatePlayer(new IntVector2(Playfield.Center.X, Playfield.Y + 4)),
            CreatePlayer(new IntVector2(Playfield.Center.X, Playfield.Bottom - 30)),
            CreatePlayer(new IntVector2(Playfield.X + 4, Playfield.Center.Y)),
            CreatePlayer(new IntVector2(Playfield.Right - 30, Playfield.Center.Y))
        ];

        Assert.Empty(new DoorwayReleaseSchedule(Playfield, new Random(5), 4).GetSidesToOpen(players));
    }

    [Fact]
    public void GetSidesToOpen_ADyingPlayerNearAWall_DoesNotKeepItShut()
    {
        var player = CreatePlayer(new IntVector2(Playfield.Center.X, Playfield.Y + 4));
        player.StartDeathForTesting();

        Assert.Contains(WallDoorSide.North, new DoorwayReleaseSchedule(Playfield, new Random(1), 4).GetSidesToOpen([player]));
    }

    [Fact]
    public void AWaveWithNoDoors_TakesNoRandomNumbers()
    {
        var schedule = new DoorwayReleaseSchedule(Playfield, new ScriptedRandom(), 0);

        Assert.False(schedule.IsReleaseDue(0, 10, 0));
        Assert.Empty(schedule.GetSidesToOpen(PlayersInTheMiddle()));
    }

    private static PlayerList PlayersInTheMiddle()
    {
        return [CreatePlayer(new IntVector2(Playfield.Center.X, Playfield.Center.Y))];
    }

    private static Player CreatePlayer(IntVector2 position)
    {
        return new Player(TestEntityParams.Create(new Random(1)), position, new LivesCounter(3)) { InvincibleForTesting = false };
    }
}
