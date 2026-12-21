using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Playfield.Walls;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Tests.Events;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>When the EvilOttos come on to the playfield, through which door, and for whom (port only; notes §167).</summary>
public sealed class PlayFieldEvilOttoTests
{
    /// <summary>Long enough for a door to open and the EvilOttos to come through it.</summary>
    private const int TicksForDoor = WallDoorTuning.OpenTicks + 2;

    /// <summary>Long enough for the longest wait to end and the EvilOttos to come.</summary>
    private const int MaxTicksToArrive = EvilOttoTuning.MaxReleaseDelayTicks + TicksForDoor;

    /// <summary>A wave with nothing in it that has to be killed.</summary>
    private static readonly WaveParams HulkWave = new(2, HulkCount: 1, EnableEvilOttos: true);

    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    [Fact(Skip = OttoFlag.NotDefinedReason, SkipUnless = nameof(OttoFlag.IsDefined), SkipType = typeof(OttoFlag))]
    public void TheyComeARandomTimeAfterTheWaveStarts_FromThreeToFifteenSeconds()
    {
        var ticks = Enumerable.Range(1, 20).Select(seed => UpdateUntilEvilOttosArrive(CreateField(HulkWave, seed: seed))).ToArray();

        Assert.All(ticks, count => Assert.InRange(count, ArcadeClock.PortTicksPerSecond * 3, (ArcadeClock.PortTicksPerSecond * 15) + TicksForDoor));
        Assert.True(ticks.Distinct().Count() > 1);
    }

    [Fact(Skip = OttoFlag.NotDefinedReason, SkipUnless = nameof(OttoFlag.IsDefined), SkipType = typeof(OttoFlag))]
    public void KillingARobotStartsTheWaitAgain()
    {
        var waveParams = new WaveParams(2, TankCount: 2, EnableEvilOttos: true);
        var ticksToArrive = UpdateUntilEvilOttosArrive(CreateField(waveParams));
        var playField = CreateField(waveParams);

        Update(playField, ticksToArrive - TicksForDoor - 1);
        playField.PlayfieldEntities.Tanks[0].Kill();
        Update(playField, EvilOttoTuning.MinReleaseDelayTicks - 1);

        Assert.Empty(playField.PlayfieldEntities.EvilOttos);
        UpdateUntilEvilOttosArrive(playField);
    }

    [Fact(Skip = OttoFlag.NotDefinedReason, SkipUnless = nameof(OttoFlag.IsDefined), SkipType = typeof(OttoFlag))]
    public void TheyNeverCome_WhenTheWaveDoesNotHaveThem()
    {
        var playField = CreateField(new WaveParams(2, HulkCount: 1));

        Update(playField, MaxTicksToArrive);

        Assert.Empty(playField.PlayfieldEntities.EvilOttos);
    }

    [Fact(Skip = OttoFlag.DefinedReason, SkipWhen = nameof(OttoFlag.IsDefined), SkipType = typeof(OttoFlag))]
    public void TheyNeverCome_AndNoDoorOpens_WhenOttoIsNotDefined()
    {
        var playField = CreateField(HulkWave);
        var wallDoorways = new WallDoorways(playField, new Random(1));

        for (var tick = 0; tick < MaxTicksToArrive; tick++)
        {
            wallDoorways.Update();
            Assert.Empty(wallDoorways.Doors);
        }

        Assert.Empty(playField.PlayfieldEntities.EvilOttos);
    }

    [Fact(Skip = OttoFlag.NotDefinedReason, SkipUnless = nameof(OttoFlag.IsDefined), SkipType = typeof(OttoFlag))]
    public void TheyWaitForEveryRobotHeldBackToComeIn()
    {
        var playField = CreateField(new WaveParams(2, HulkCount: 1, GruntReserveCount: 5, EnableEvilOttos: true));

        Update(playField, MaxTicksToArrive);

        Assert.Empty(playField.PlayfieldEntities.EvilOttos);
    }

    [Fact(Skip = OttoFlag.NotDefinedReason, SkipUnless = nameof(OttoFlag.IsDefined), SkipType = typeof(OttoFlag))]
    public void TheyComeOnce_AndAreAnnouncedOnce_WithOneForEachPlayer()
    {
        var recording = new RecordingGameEvents();
        var playField = CreateField(HulkWave, recording, true);

        Update(playField, MaxTicksToArrive * 2);

        Assert.Equal(playField.Players, playField.PlayfieldEntities.EvilOttos.Select(evilOtto => evilOtto.TargetPlayer));
        Assert.Single(recording.Events, gameEvent => gameEvent.Kind == GameEventKind.EvilOttosArrived);
    }

    [Fact(Skip = OttoFlag.NotDefinedReason, SkipUnless = nameof(OttoFlag.IsDefined), SkipType = typeof(OttoFlag))]
    public void TheWaveIsWonWithoutKillingThem_EvenWhileTheirDoorIsOpen()
    {
        var playField = CreateField(new WaveParams(2, TankCount: 1, EnableEvilOttos: true));
        UpdateUntilEvilOttosArrive(playField);
        Assert.Single(playField.PlayfieldEntities.EvilOttos);

        playField.PlayfieldEntities.Tanks[0].Kill();

        Assert.True(playField.IsWaveCleared());
    }

    [Fact]
    public void ALaserIsSpentOnOne_WhichIsNeitherHurtNorMovedNorWorthAnything()
    {
        var playField = CreateField(HulkWave);
        var evilOtto = new EvilOtto(playField.EntityParams, new IntVector2(120, 120), playField.Player);
        playField.PlayfieldEntities.EvilOttos.Add(evilOtto);
        var position = evilOtto.Position;
        var enemyKindRow = EnemyKinds.GetInfo(EnemyKind.EvilOtto);

        enemyKindRow.LaserHit(playField, evilOtto, Direction8.Right);

        Assert.True(evilOtto.IsAlive());
        Assert.Equal(position, evilOtto.Position);
        Assert.Equal(0, enemyKindRow.Score);
    }

    [Fact]
    public void OneKillsThePlayerItCatches()
    {
        var playField = CreateField(HulkWave);
        playField.Players.SetInvincibleForTesting(false);
        playField.PlayfieldEntities.Hulks.Clear();
        playField.PlayfieldEntities.EvilOttos.Add(new EvilOtto(playField.EntityParams, playField.Player.Position, playField.Player));

        Update(playField, 1);

        Assert.False(playField.Player.IsAlive());
    }

    private static PlayField CreateField(WaveParams waveParams, RecordingGameEvents? recording = null, bool secondPlayer = false, int seed = 1)
    {
        var builder = new PlayFieldBuilder().WithParameters(waveParams).WithSeed(seed);
        if (recording is not null)
            builder.WithGameEvents(recording);
        if (secondPlayer)
            builder.WithSecondPlayer(new PlayerStateParams(new FakeInputSource(), new LivesCounter(3), new ScoreBoard(0)));

        var playField = builder.Build();
        playField.SkipWaveStart();
        return playField;
    }

    private static void Update(PlayField playField, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            playField.Update(OneTick);
    }

    /// <summary>Runs the playfield until an EvilOtto is on it, and fails if none comes.</summary>
    /// <returns>How many ticks it took.</returns>
    private static int UpdateUntilEvilOttosArrive(PlayField playField)
    {
        for (var tick = 1; tick <= MaxTicksToArrive; tick++)
        {
            playField.Update(OneTick);
            if (playField.PlayfieldEntities.EvilOttos.Count > 0)
                return tick;
        }

        Assert.Fail("No EvilOtto came.");
        return 0;
    }
}
