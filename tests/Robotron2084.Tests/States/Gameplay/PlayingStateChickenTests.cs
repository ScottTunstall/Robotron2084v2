using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Gameplay;
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>
///     A player who ends a wave with a family member left alive on the field, or who rescued none of the family in it, is a
///     chicken in the next wave.
/// </summary>
public sealed class PlayingStateChickenTests
{
    [Fact]
    public void ClearingAWave_WithTheFamilyStillOnTheField_MakesThePlayerAChicken()
    {
        Assert.True(IsChickenAfterClearingAWave(_ => { }));
    }

    [Fact]
    public void ClearingAWave_WithOneFamilyMemberLeftAlive_MakesThePlayerAChicken_EvenIfTheyRescuedAnother()
    {
        Assert.True(IsChickenAfterClearingAWave(playField =>
        {
            RescueOne(playField);
            KillAll(GetFamily(playField).Skip(1));
        }));
    }

    [Fact]
    public void ClearingAWave_WithTheWholeFamilyKilled_MakesThePlayerAChicken_AsTheyRescuedNoOne()
    {
        Assert.True(IsChickenAfterClearingAWave(playField => KillAll(GetFamily(playField))));
    }

    [Fact]
    public void ClearingAWave_WithOneRescuedAndTheRestKilled_DoesNotMakeThePlayerAChicken()
    {
        Assert.False(IsChickenAfterClearingAWave(playField =>
        {
            RescueOne(playField);
            KillAll(GetFamily(playField));
        }));
    }

    [Fact]
    public void ClearingAWave_WithOneRescuedAndNoOneLeftAlive_ClearsTheChicken()
    {
        Assert.False(IsChickenAfterClearingAWave(playField =>
        {
            RescueOne(playField);
            KillAll(GetFamily(playField));
        }, true));
    }

    [Theory]
    [InlineData(1, false, false)]
    [InlineData(2, false, false)]
    [InlineData(1, true, true)]
    [InlineData(2, true, true)]
    [InlineData(null, false, true)]
    public void InATwoPlayerSimultaneousGame_ARescueByEitherPlayerCountsForBoth(int? rescuerNumber, bool isOneLeftAlive,
        bool expectedIsChicken)
    {
        var skipWaveInputSource = new SkipWaveInputSource();
        var gameSession = GameSession.CreateNewGame(GameMode.TwoPlayerSimultaneous, skipWaveInputSource, new FakeInputSource());
        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);
        var gameStateManager = new GameStateManager(playingState);
        playingState.Update(new Microsoft.Xna.Framework.GameTime(), gameStateManager);
        var playField = playingState.GetPlayField();
        if (rescuerNumber is { } number)
            RescueOne(playField, playField.Players[number - 1]);

        KillAll(GetFamily(playField).Skip(isOneLeftAlive ? 1 : 0));
        skipWaveInputSource.IsSkipWaveHeld = true;
        playingState.Update(new Microsoft.Xna.Framework.GameTime(), gameStateManager);

        Assert.All(gameSession.PlayerSlots, playerSlot => Assert.Equal(2, playerSlot.Wave));
        Assert.All(gameSession.PlayerSlots, playerSlot => Assert.Equal(expectedIsChicken, playerSlot.IsChicken));
    }

    [Fact]
    public void ARescueOnAnEarlierLifeInTheWave_Counts()
    {
        var skipWaveInputSource = new SkipWaveInputSource();
        var gameSession = GameSession.CreateNewGame(skipWaveInputSource, 1);
        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);
        var gameStateManager = new GameStateManager(playingState);
        playingState.Update(new Microsoft.Xna.Framework.GameTime(), gameStateManager);
        var firstPlayField = playingState.GetPlayField();
        RescueOne(firstPlayField);

        // The test sprites have no pixels, so nothing may come near enough to an electrode to be tested for touching it.
        firstPlayField.PlayfieldEntities.Electrodes.Clear();
        firstPlayField.Players.SetInvincibleForTesting(false);
        firstPlayField.Player.Kill();
        for (var tick = 0; tick < 1000 && ReferenceEquals(firstPlayField, playingState.GetPlayField()); tick++)
            playingState.Update(new Microsoft.Xna.Framework.GameTime(), gameStateManager);

        Assert.NotSame(firstPlayField, playingState.GetPlayField());
        playingState.GetPlayField().PlayfieldEntities.Electrodes.Clear();
        KillAll(GetFamily(playingState.GetPlayField()));
        for (var tick = 0; tick < 1000 && gameSession.GetCurrent().Wave == 1; tick++)
        {
            skipWaveInputSource.IsSkipWaveHeld = !skipWaveInputSource.IsSkipWaveHeld;
            playingState.Update(new Microsoft.Xna.Framework.GameTime(), gameStateManager);
        }

        Assert.Equal(2, gameSession.GetCurrent().Wave);
        Assert.False(gameSession.GetCurrent().IsChicken);
    }

    [Fact]
    public void ASkipWaveKeyHeldFromTheMenu_DoesNotSkipTheFirstWave()
    {
        var skipWaveInputSource = new SkipWaveInputSource { IsSkipWaveHeld = true };
        var gameSession = GameSession.CreateNewGame(skipWaveInputSource, 1);
        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);

        playingState.Update(new Microsoft.Xna.Framework.GameTime(), new GameStateManager(playingState));

        Assert.Equal(1, gameSession.GetCurrent().Wave);
    }

    /// <summary>Plays the first wave to its end and says whether the player is then a chicken.</summary>
    /// <param name="settleFamily">What happens to the family members before the wave ends. There are at least two.</param>
    /// <param name="isChickenBefore">True when the player is a chicken already as the wave starts.</param>
    private static bool IsChickenAfterClearingAWave(Action<PlayField> settleFamily, bool isChickenBefore = false)
    {
        var skipWaveInputSource = new SkipWaveInputSource();
        var gameSession = GameSession.CreateNewGame(skipWaveInputSource, 1);
        var playerSlot = gameSession.GetCurrent();
        if (isChickenBefore)
            MakeChicken(playerSlot);

        Assert.Equal(isChickenBefore, playerSlot.IsChicken);
        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);
        var gameStateManager = new GameStateManager(playingState);

        // The skip-wave key must be seen up before it goes down.
        playingState.Update(new Microsoft.Xna.Framework.GameTime(), gameStateManager);
        Assert.Equal(1, playerSlot.Wave);

        Assert.True(GetFamily(playingState.GetPlayField()).Count >= 2, "the wave has too small a family for this test");
        settleFamily(playingState.GetPlayField());

        skipWaveInputSource.IsSkipWaveHeld = true;
        playingState.Update(new Microsoft.Xna.Framework.GameTime(), gameStateManager);

        Assert.Equal(2, playerSlot.Wave);
        return playerSlot.IsChicken;
    }

    /// <summary>Gets the family members still on the field.</summary>
    private static List<FamilyMember> GetFamily(PlayField playField)
    {
        return playField.PlayfieldEntities.FamilyList.Where(familyMember => familyMember.IsAlive()).ToList();
    }

    private static void KillAll(IEnumerable<FamilyMember> familyMembers)
    {
        foreach (var familyMember in familyMembers)
            familyMember.Kill();
    }

    private static void RescueOne(PlayField playField)
    {
        RescueOne(playField, playField.Player);
    }

    private static void RescueOne(PlayField playField, Player rescuer)
    {
        GetFamily(playField)[0].Rescue();
        playField.PlayfieldPlayers.GetState(rescuer).CountRescuedFamilyMembers();
    }

    private static void MakeChicken(PlayerSlot playerSlot)
    {
        playerSlot.RecordWaveCleared(true);
    }

    /// <summary>An input source whose skip-wave key the test presses and lets go.</summary>
    private sealed class SkipWaveInputSource : IPlayerInputSource
    {
        public bool IsSkipWaveHeld { get; set; }

        public PlayerInputState Poll()
        {
            return new PlayerInputState(IntVector2.Zero, IntVector2.Zero, false, IsSkipWaveHeld);
        }
    }
}
