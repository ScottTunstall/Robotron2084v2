using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Players;
using Robotron2084.Events.Models;
using Robotron2084.Persistence;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield.Walls;

/// <summary>When the EvilOttos are due, and the door they come in through (port only; notes §167).</summary>
public sealed class EvilOttoReleaseScheduleTests
{
    private const int EdgeGap = 4;
    private const int FarEdgeGap = 30;

    private static readonly WaveParams WaveWithNothingToKill = new(2, EnableEvilOttos: true);

    private static readonly Rectangle Playfield = PlayFieldBuilder.DefaultBounds;

    private static readonly IntVector2 AtLeft = new(Playfield.X + EdgeGap, Playfield.Center.Y);
    private static readonly IntVector2 AtRight = new(Playfield.Right - FarEdgeGap, Playfield.Center.Y);
    private static readonly IntVector2 BottomLeft = new(Playfield.X + EdgeGap, Playfield.Bottom - FarEdgeGap);
    private static readonly IntVector2 BottomRight = new(Playfield.Right - FarEdgeGap, Playfield.Bottom - FarEdgeGap);

    [Theory]
    [InlineData(0, 0, 0, 0, 0, true)]
    [InlineData(0, 0, 0, 2, 0, true)]
    [InlineData(0, 0, 0, 3, 0, false)]
    [InlineData(0, 0, 0, 2, 20, true)]
    [InlineData(0, 2, 0, 0, 0, true)]
    [InlineData(0, 1, 0, 1, 0, true)]
    [InlineData(0, 2, 0, 1, 0, false)]
    [InlineData(1, 0, 0, 0, 0, false)]
    [InlineData(0, 0, 1, 0, 0, false)]
    public void TheyAreDueWithNoGruntsOrBrains_AndFewerThanThreeKillableEnemies_SoNotCountingHulks(
        int grunts, int tanks, int brains, int spheroids, int hulks, bool isExpected)
    {
        var evilOttoReleaseSchedule = CreateSchedule(new WaveParams(2, grunts, TankCount: tanks, BrainCount: brains, SpheroidCount: spheroids,
            HulkCount: hulks, EnableEvilOttos: true));

        Update(evilOttoReleaseSchedule, EvilOttoTuning.MaxReleaseDelayTicks);

        Assert.Equal(isExpected, evilOttoReleaseSchedule.IsReleaseDue());
    }

    [Theory]
    [InlineData(GameStyle.Extended, GameMode.OnePlayer, true)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerAlternate, true)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerSimultaneous, true)]
    [InlineData(GameStyle.Classic, GameMode.OnePlayer, false)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerSimultaneous, false)]
    public void OnARealGamesSecondWave_TheyAreDueOnceTheGruntsAreDead_InExtendedOnly(GameStyle gameStyle, GameMode gameMode, bool isExpected)
    {
        var waveParams = new WaveTableReader().ReadWave(2, gameStyle, gameMode);
        var playField = CreatePlayField(waveParams);
        var evilOttoReleaseSchedule = new EvilOttoReleaseSchedule(playField, CreateWallDoors(), new Random(1));
        Update(evilOttoReleaseSchedule, EvilOttoTuning.MaxReleaseDelayTicks);
        Assert.False(evilOttoReleaseSchedule.IsReleaseDue());

        foreach (var grunt in playField.PlayfieldEntities.Grunts.GetAlive().ToList())
            grunt.Kill();

        Assert.Equal(isExpected, evilOttoReleaseSchedule.IsReleaseDue());
    }

    [Fact]
    public void TheWaitIsThreeSecondsAtTheShortest_AndFifteenAtTheLongest()
    {
        var waits = Enumerable.Range(1, 2000).Select(seed => CountTicksUntilDue(CreateSchedule(WaveWithNothingToKill, seed))).ToArray();

        Assert.Equal(3 * ArcadeClock.PortTicksPerSecond, waits.Min());
        Assert.Equal(15 * ArcadeClock.PortTicksPerSecond, waits.Max());
    }

    [Theory]
    [InlineData(GameEventKind.EnemyKilled, EnemyKind.Tank, true)]
    [InlineData(GameEventKind.EnemyKilled, EnemyKind.Prog, true)]
    [InlineData(GameEventKind.GorfKilled, null, true)]
    [InlineData(GameEventKind.EnemyKilled, EnemyKind.Electrode, false)]
    [InlineData(GameEventKind.EnemyKilled, EnemyKind.Spark, false)]
    [InlineData(GameEventKind.EnemyKilled, EnemyKind.TankShell, false)]
    [InlineData(GameEventKind.EnemyKilled, EnemyKind.CruiseMissile, false)]
    [InlineData(GameEventKind.HulkKnockedBack, null, false)]
    [InlineData(GameEventKind.FamilyMemberKilled, null, false)]
    public void OnlyARobotsDeathStartsTheWaitAgain(GameEventKind gameEventKind, EnemyKind? enemyKind, bool isExpected)
    {
        var evilOttoReleaseSchedule = CreateSchedule(WaveWithNothingToKill);
        Update(evilOttoReleaseSchedule, EvilOttoTuning.MaxReleaseDelayTicks);
        Assert.True(evilOttoReleaseSchedule.IsReleaseDue());

        evilOttoReleaseSchedule.Handle(new GameEvent(gameEventKind, IntVector2.Zero, enemyKind));

        Assert.Equal(isExpected, !evilOttoReleaseSchedule.IsReleaseDue());
    }

    [Fact]
    public void AWaveWithoutThemTakesNoRandomNumbers()
    {
        var random = new Random(5);
        var evilOttoReleaseSchedule = new EvilOttoReleaseSchedule(CreatePlayField(new WaveParams(2)), CreateWallDoors(), random);

        evilOttoReleaseSchedule.Handle(new GameEvent(GameEventKind.EnemyKilled, IntVector2.Zero, EnemyKind.Grunt));

        Assert.Equal(new Random(5).Next(), random.Next());
    }

    [Fact]
    public void WithOnePlayer_ItIsTheDoorAcrossThePlayfield()
    {
        Assert.Equal(WallDoorSide.East, GetSide(AtLeft));
        Assert.Equal(WallDoorSide.West, GetSide(AtRight));
        Assert.Equal(WallDoorSide.East, GetSide(BottomLeft));
        Assert.Equal(WallDoorSide.West, GetSide(BottomRight));
    }

    [Fact]
    public void WithTwoPlayers_ItIsNotNextToEitherOfThem()
    {
        Assert.Equal(WallDoorSide.North, GetSide(BottomLeft, BottomRight));
        Assert.Contains(GetSide(AtLeft, AtRight), new[] { WallDoorSide.North, WallDoorSide.South });
    }

    private static int CountTicksUntilDue(EvilOttoReleaseSchedule evilOttoReleaseSchedule)
    {
        var ticks = 0;
        while (!evilOttoReleaseSchedule.IsReleaseDue() && ticks <= EvilOttoTuning.MaxReleaseDelayTicks)
        {
            evilOttoReleaseSchedule.Update();
            ticks++;
        }

        return ticks;
    }

    private static PlayField CreatePlayField(WaveParams waveParams)
    {
        var playField = new PlayFieldBuilder().WithParameters(waveParams).Build();
        playField.SkipWaveStart();
        return playField;
    }

    private static EvilOttoReleaseSchedule CreateSchedule(WaveParams waveParams, int seed = 1)
    {
        return new EvilOttoReleaseSchedule(CreatePlayField(waveParams), CreateWallDoors(), new Random(seed));
    }

    private static WallDoors CreateWallDoors()
    {
        return new WallDoors(Playfield, new RecordingWallDoorEvents());
    }

    private static void Update(EvilOttoReleaseSchedule evilOttoReleaseSchedule, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            evilOttoReleaseSchedule.Update();
    }

    private static WallDoorSide GetSide(params IntVector2[] playerPositions)
    {
        var evilOttoReleaseSchedule = CreateSchedule(new WaveParams(1));
        PlayerList players = [.. playerPositions.Select(position => new Player(TestEntityParams.Create(new Random(1)), position, new LivesCounter(3)))];
        return evilOttoReleaseSchedule.GetSideFurthestFromPlayers(players);
    }
}
