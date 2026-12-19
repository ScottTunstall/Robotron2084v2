using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Events.Models;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Tests.Events;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     PHASE D family members (ROM RRH11): wave spawn (Mikeys/mommies/daddies counts), bounded
///     table walk, hulk-kill → skull marker, player touch → rescue with the
///     running save count (1000-5000, ROM SAVCNT/PCFLG), wave clear independent
///     of family members, and the rescue count starting at none on every wave (ROM PLINIT).
/// </summary>
public sealed class PlayFieldFamilyMemberTests
{
    [Fact]
    public void Constructor_SpawnsTheWaveFamilyMemberCounts()
    {
        var playField = CreateField(FamilyMemberWave(2, 1, 3));

        Assert.Equal(2, playField.PlayfieldEntities.FamilyList.Count(h => h.Kind == FamilyMemberKind.Mommy));
        Assert.Equal(1, playField.PlayfieldEntities.FamilyList.Count(h => h.Kind == FamilyMemberKind.Daddy));
        Assert.Equal(3, playField.PlayfieldEntities.FamilyList.Count(h => h.Kind == FamilyMemberKind.Mikey));
        // ROM HUMSTV spawn order: Mikeys, then mommies, then daddies — the list order
        // matters (the hulk "last slot" target is the last-spawned member).
        Assert.Equal(FamilyMemberKind.Mikey, playField.PlayfieldEntities.FamilyList[0].Kind);
        Assert.Equal(FamilyMemberKind.Daddy, playField.PlayfieldEntities.FamilyList[^1].Kind);
    }

    [Fact]
    public void EveryWaveStartsWithNoRescues_SoTheFirstFamilyMemberSavedPaysTheFirstBonus()
    {
        var first = CreateField(FamilyMemberWave(0, 0, 1));
        first.SkipWaveStart();
        first.PlayfieldEntities.FamilyList[0].MoveTo(first.Player.Position);
        first.Update(new GameTime());
        Assert.Equal(1, first.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);

        // ROM PLINIT clears SAVCNT as each wave starts, so the next wave pays 1000 again, not 2000.
        var next = CreateField(FamilyMemberWave(0, 0, 1));
        next.SkipWaveStart();
        Assert.Equal(0, next.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
        next.PlayfieldEntities.FamilyList[0].MoveTo(next.Player.Position);
        next.Update(new GameTime());

        Assert.Equal(1, next.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
        Assert.Equal(ScoreValues.RescueBonus(1), next.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
    }

    [Fact]
    public void FamilyMember_StepCadence_RunsOnTheClockUnitAccumulator()
    {
        // 16 fiftieths of a second = 19.2 port ticks (the period is a deliberate override of the
        // ROM's NAP 8 — see FamilyMember.BeatIntervalArcadeFrames and notes §70), so the clock-unit
        // clock fires ceil(19.2k) ticks after the FIRST step: 20, 39, 58, 77, 96 … The
        // truncated PortTicks(16) = 19 fired every 19 — a tick further ahead every five
        // steps. The first step itself is the stagger's last tick (notes §88), which is
        // why the grid is measured from it rather than from the object's creation.
        // The family member is driven directly so a wave change cannot swap the object out.
        var playField = CreateField(FamilyMemberWave(0, 0, 4));
        for (var tick = 0; tick < 130; tick++)
            playField.Update(OneTick()); // the robots are held until the game goes live

        var inner = playField.PlayfieldWall.PlayfieldBounds;
        var familyMember = new FamilyMember(TestEntityParams.Create(new Random(7)), new IntVector2(inner.Center.X, inner.Center.Y), FamilyMemberKind.Mommy);

        List<int> starts = new();
        var seen = 0;
        for (var tick = 1; tick <= 400 && starts.Count < 10; tick++)
        {
            familyMember.Update(OneTick(), playField);
            if (familyMember.StepCount > seen)
            {
                seen = familyMember.StepCount;
                starts.Add(tick);
            }
        }

        Assert.Equal(10, starts.Count);
        int[] expected = { 0, 20, 39, 58, 77, 96, 116, 135, 154, 173 }; // ceil(19.2k)
        Assert.Equal(expected, starts.Select(t => t - starts[0]));
    }

    [Fact]
    public void FamilyMembers_MoveOverTime()
    {
        var playField = CreateField(FamilyMemberWave(0, 0, 4));
        var first = playField.PlayfieldEntities.FamilyList[0];
        var firstPosition = first.Position;
        var anyMoved = false;

        for (var tick = 0; tick < 300 && !anyMoved; tick++)
        {
            playField.Update(OneTick());
            anyMoved = first.Position != firstPosition;
        }

        Assert.True(anyMoved, "no family member moved in 300 ticks");
    }

    [Fact]
    public void FamilyMembers_StayInsideTheField_OverManyTicks()
    {
        var playField = CreateField(FamilyMemberWave(2, 2, 2));
        var inner = playField.PlayfieldWall.PlayfieldBounds;

        for (var tick = 0; tick < 600; tick++)
        {
            playField.Update(OneTick());
            foreach (var familyMember in playField.PlayfieldEntities.FamilyList)
            {
                Assert.InRange(familyMember.GetBounds().X, inner.X, inner.Right - familyMember.GetBounds().Width);
                Assert.InRange(familyMember.GetBounds().Y, inner.Y, inner.Bottom - familyMember.GetBounds().Height);
                Assert.True(familyMember.GetBounds().Right <= inner.Right && familyMember.GetBounds().Bottom <= inner.Bottom,
                    $"tick {tick}: family member {familyMember.GetBounds()} escapes {inner}");
            }
        }
    }

    [Fact]
    public void Hulk_Contact_KillsFamilyMember_LeavesSkull_NoScore()

    {
        var playField = CreateField(FamilyMemberWave(0, 0, 1, 1));

        // The hulk waits for STATUS (`HULK LDA STATUS WAIT FOR STATUS TO GO`) and the ROM
        // creates its collision process only after the wave-start appear, so no robot can touch
        // a family member before the game goes live — run through the start of the wave first (notes §88).
        for (var tick = 0; tick < WaveStartTicks.UntilLive(playField); tick++)
            playField.Update(OneTick());

        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        var scoreBefore = playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score;
        familyMember.MoveTo(playField.PlayfieldEntities.Hulks[0].Position);

        playField.Update(OneTick());

        Assert.Equal(EntityLifeState.Dead, familyMember.LifeState);
        Assert.Empty(playField.PlayfieldEntities.FamilyList); // pruned after the update
        Assert.Single(playField.PlayfieldEntities.Skulls);
        Assert.Equal(familyMember.Position, playField.PlayfieldEntities.Skulls[0].Position); // skull at the death spot
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
        Assert.Equal(scoreBefore, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score); // robot kills pay nothing
    }

    [Fact]
    public void Hulk_Contact_AnnouncesThatAHulkKilledTheFamilyMember()
    {
        var recording = new RecordingGameEvents();
        var playField = new PlayFieldBuilder().WithParameters(FamilyMemberWave(0, 0, 1, 1)).WithSeed(99).WithGameEvents(recording).Build();
        for (var tick = 0; tick < WaveStartTicks.UntilLive(playField); tick++)
            playField.Update(OneTick());
        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        familyMember.MoveTo(playField.PlayfieldEntities.Hulks[0].Position);

        playField.Update(OneTick());

        Assert.Equal(new GameEvent(GameEventKind.HulkKilledFamilyMember, familyMember.Position),
            Assert.Single(recording.Events, gameEvent => gameEvent.Kind == GameEventKind.HulkKilledFamilyMember));
    }

    [Fact]
    public void Player_TouchingFamilyMember_RescuesWithFirstBonus()
    {
        var playField = CreateField(FamilyMemberWave(0, 0, 1));
        playField.SkipWaveStart();
        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        var scoreBefore = playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score;
        familyMember.MoveTo(playField.Player.Position);

        playField.Update(new GameTime());

        Assert.Equal(EntityLifeState.Dead, familyMember.LifeState);
        Assert.Equal(1, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
        Assert.Equal(scoreBefore + ScoreValues.RescueBonus(1), playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
        Assert.Empty(playField.PlayfieldEntities.Skulls); // a rescue leaves no skull (ROM: PCFLG path)
    }

    [Fact]
    public void Rescue_LeavesBonusMarker_AtTheRescueSpot_ThatExpires()
    {
        var playField = CreateField(FamilyMemberWave(0, 0, 1));
        playField.SkipWaveStart();
        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        familyMember.MoveTo(playField.Player.Position);

        playField.Update(new GameTime());

        Assert.Single(playField.PlayfieldEntities.RescueBonusMarkers);
        Assert.Equal(familyMember.Position, playField.PlayfieldEntities.RescueBonusMarkers[0].Position);

        for (var tick = 0; tick < ArcadeClock.ToPortTicks(60) - 1; tick++)
            playField.Update(new GameTime());

        Assert.Single(playField.PlayfieldEntities.RescueBonusMarkers); // still up just before the linger ends

        playField.Update(new GameTime());
        Assert.Empty(playField.PlayfieldEntities.RescueBonusMarkers); // pruned once expired
    }

    [Fact]
    public void Rescues_KeepRunningCountUntilTheCap()
    {
        var playField = CreateField(FamilyMemberWave(0, 0, 9));
        playField.SkipWaveStart();
        foreach (var familyMember in playField.PlayfieldEntities.FamilyList)
            familyMember.MoveTo(playField.Player.Position);

        var scoreBefore = playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score;
        playField.Update(new GameTime());

        // ROM: SAVCNT itself is uncapped (INC SAVCNT); only the score lookup
        // caps at 5 (CMPA #5 / BLS → SVITAB index). Nine rescues in one tick pay
        // 1000, 2000, 3000, 4000, then the 5000 cap five times.
        Assert.Equal(9, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
        Assert.Equal(scoreBefore + 10000 + 5 * ScoreValues.RescueBonus(5), playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
    }

    [Fact]
    public void SkullMarker_ExpiresAfterItsLinger()
    {
        var playField = CreateField(FamilyMemberWave(0, 0, 1, 1));

        for (var tick = 0;
             tick < WaveStartTicks.UntilLive(playField);
             tick++)
            playField.Update(OneTick()); // the hulk cannot act until the game is live (notes §88)

        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        familyMember.MoveTo(playField.PlayfieldEntities.Hulks[0].Position);
        playField.Update(OneTick());
        Assert.Single(playField.PlayfieldEntities.Skulls);

        for (var tick = 0; tick < ArcadeClock.ToPortTicks(90) - 1; tick++)
            playField.Update(OneTick());

        Assert.Single(playField.PlayfieldEntities.Skulls); // still up just before the linger ends

        playField.Update(OneTick());
        Assert.Empty(playField.PlayfieldEntities.Skulls); // pruned once expired
    }

    [Fact]
    public void TheFieldChangesThePlayersOwnScoreAndLives()
    {
        // The HUD draws the SESSION's slots. The score and the lives live in the player's slot for the whole game, and
        // the field changes those same counters, so a point or a spare life shows the moment it happens, with nothing
        // copied (notes §97).
        PlayerSlot playerSlot = new(1, new FakeInputSource(), new LivesCounter(3), 1, new ScoreBoard(0));
        var playField = new PlayFieldBuilder().WithParameters(FamilyMemberWave(0, 0, 1)).WithSeed(99)
            .WithScoreBoard(playerSlot.ScoreBoard).WithLivesCounter(playerSlot.LivesCounter).Build();
        playField.SkipWaveStart();

        playField.Update(new GameTime());
        Assert.Equal(0, playerSlot.Score);
        Assert.Equal(3, playerSlot.Lives);

        var familyMember = playField.PlayfieldEntities.FamilyList[0];
        familyMember.MoveTo(playField.Player.Position);
        playField.Update(new GameTime());
        Assert.Equal(ScoreValues.RescueBonus(1), playerSlot.Score);

        playField.Player.AddLife();
        Assert.Equal(4, playerSlot.Lives);
    }

    [Fact]
    public void WaveClear_DoesNotRequireFamilyMembersGone()
    {
        var playField = CreateField(FamilyMemberWave(1, 1, 1));

        Assert.True(playField.IsWaveCleared()); // no robots → cleared even with family members alive (ROM WVCHEK)
    }

    private static PlayField CreateField(WaveParams waveParams)
    {
        return new PlayFieldBuilder().WithParameters(waveParams).WithSeed(99).Build();
    }

    private static WaveParams FamilyMemberWave(int mom, int daddy, int mikey, int hulks = 0)
    {
        return new WaveParams(
            1,
            0,
            0,
            mom,
            daddy,
            mikey,
            hulks);
    }

    /// <summary>
    ///     One port tick.
    /// </summary>
    private static GameTime OneTick()
    {
        return new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));
    }
}
