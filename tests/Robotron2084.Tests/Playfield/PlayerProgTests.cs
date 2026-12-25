using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     In a two-player simultaneous game a brain that touches a player can take them and turn them into a prog that goes
///     for the other player (port only, notes §158). However it ends, the player taken is lost; they come back at once
///     when the prog is gone, or when they or the brain are shot first, leaving a skull.
/// </summary>
public sealed class PlayerProgTests
{
    /// <summary>Long enough for a brain to finish reprogramming: 20 rounds of two shakes, 2 arcade frames each, and 2 more.</summary>
    private const int ReprogrammingTicks = 105;

    private static readonly GameTime TickGameTime = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    [Fact]
    public void ABrainTouchingAPlayer_WhenItAlwaysTakes_HoldsThem_AndTheyLoseALife()
    {
        var (playField, secondLives) = CreateField();
        var (playerTwo, brain) = PutBrainOnPlayerTwo(playField);

        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsBeingReprogrammed);
        Assert.True(playerTwo.IsDying());
        Assert.True(brain.IsReprogramming());
        Assert.Same(playerTwo, brain.GetVictim());
        Assert.Equal(2, secondLives.Lives);
        Assert.True(playField.Players[0].IsAlive());
    }

    [Fact]
    public void ABrainTouchingAPlayer_KillsThem_WhenTheChanceIsNever()
    {
        var (playField, _) = CreateField(PlayerProgChance.Never);
        var (playerTwo, brain) = PutBrainOnPlayerTwo(playField);

        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsDying());
        Assert.False(playerTwo.IsBeingReprogrammed);
        Assert.False(brain.IsReprogramming());
    }

    [Fact]
    public void ABrainTouchingAPlayer_KillsThem_WhenTheOtherPlayerIsNotOnTheField()
    {
        var (playField, _) = CreateField();
        playField.Players[0].TakeOutOfPlay();
        var (playerTwo, brain) = PutBrainOnPlayerTwo(playField);

        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsDying());
        Assert.False(playerTwo.IsBeingReprogrammed);
        Assert.False(brain.IsReprogramming());
    }

    [Fact]
    public void ABrainTouchingTheOnlyPlayer_KillsThem()
    {
        var playField = new PlayFieldBuilder().WithPlayerInvincible(false).WithPlayerProgChance(PlayerProgChance.Always).Build();
        playField.SkipWaveStart();
        var brain = CreateBrain(playField.Player.Position);
        playField.PlayfieldEntities.Brains.Add(brain);

        playField.Update(TickGameTime);

        Assert.True(playField.Player.IsDying());
        Assert.False(playField.Player.IsBeingReprogrammed);
        Assert.False(brain.IsReprogramming());
    }

    [Fact]
    public void WhenTheReprogrammingIsOver_ThePlayerIsAProgThatLooksLikeThem_AndStaysOutUntilItIsGone_ThenComesBackAtOnce()
    {
        var (playField, _) = CreateField();
        var (playerTwo, brain) = PutBrainOnPlayerTwo(playField);
        MovePlayerOneFarAway(playField);

        RunTicks(playField, ReprogrammingTicks);

        Assert.True(playerTwo.IsDead());
        Assert.False(playerTwo.IsBeingReprogrammed);
        Assert.False(brain.IsReprogramming());
        var prog = Assert.Single(playField.PlayfieldEntities.Progs);
        Assert.Same(playerTwo, prog.FormerPlayer);
        Assert.Null(prog.Kind);
        Assert.Equal(playerTwo.GetBounds().Size, prog.GetBounds().Size);
        Assert.Empty(playField.PlayfieldEntities.Skulls);

        // Player 1 must stay on the field, or player 2 would come back anyway.
        playField.Players[0].InvincibleForTesting = true;
        brain.Kill();
        RunTicks(playField, PlayerTuning.RejoinDelayTicks * 2);

        Assert.True(playField.Players[0].IsAlive());
        Assert.True(playerTwo.IsDead());

        prog.Kill();
        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsAlive());
        Assert.True(playerTwo.IsInvincible());
    }

    [Fact]
    public void APlayerWhoseProgIsLoose_ComesBack_WhenTheOtherPlayerIsNoLongerOnTheField()
    {
        var (playField, _) = CreateField();
        var (playerTwo, brain) = PutBrainOnPlayerTwo(playField);
        MovePlayerOneFarAway(playField);
        RunTicks(playField, ReprogrammingTicks);
        brain.Kill();
        Assert.Single(playField.PlayfieldEntities.Progs, prog => prog.IsAlive());

        playField.Players[0].TakeOutOfPlay();
        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsAlive());
    }

    [Fact]
    public void ShootingAHeldPlayer_LosesThemWithASkull_NoDeathAnimation_ScoresForTheShooter_AndTheyComeBackAtOnce()
    {
        var (playField, _) = CreateField();
        var (playerTwo, brain) = PutBrainOnPlayerTwo(playField);
        playField.Update(TickGameTime);
        Assert.True(playerTwo.IsBeingReprogrammed);

        Assert.True(playField.PlayfieldPlayers.TryFireLaser(playField.Players[0], playerTwo.Position, Direction8.Down));
        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsDead());
        Assert.False(playerTwo.IsBeingReprogrammed);
        Assert.False(brain.IsReprogramming());
        Assert.True(brain.IsAlive());
        Assert.Single(playField.PlayfieldEntities.Skulls);
        Assert.Empty(playField.PlayfieldEntities.Progs);
        Assert.Equal(ScoreValues.HeldPlayer, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);

        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsAlive());
    }

    [Fact]
    public void ShootingTheBrainHoldingAPlayer_LosesThemWithASkull_AndTheyComeBackAtOnce()
    {
        var (playField, _) = CreateField();
        var (playerTwo, brain) = PutBrainOnPlayerTwo(playField);
        playField.Update(TickGameTime);

        brain.Kill();
        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsDead());
        Assert.Single(playField.PlayfieldEntities.Skulls);
        Assert.Empty(playField.PlayfieldEntities.Progs);

        playField.Update(TickGameTime);

        Assert.True(playerTwo.IsAlive());
    }

    [Fact]
    public void AProgThatWasAPlayer_GoesForTheOtherPlayer_EvenWhenTheyAreNearer()
    {
        var (playField, _) = CreateField();
        var playerOne = playField.Players[0];
        var playerTwo = playField.Players[1];

        Assert.Equal(playerOne.Position, playField.PlayfieldPlayers.GetNearestPlayerPosition(playerTwo.Position, playerTwo));
        Assert.Equal(playerTwo.Position, playField.PlayfieldPlayers.GetNearestPlayerPosition(playerTwo.Position, null));
    }

    [Fact]
    public void ShootingAProgThatWasAPlayer_LeavesASkull()
    {
        var (playField, _) = CreateField();
        var bounds = playField.GetPlayfieldBounds();
        IntVector2 spot = new(bounds.X + 200, bounds.Y + 100);
        playField.PlayfieldEntities.Progs.Add(new Prog(TestEntityParams.Create(new Random(1)), spot, playField.Players[1]));

        Assert.True(playField.PlayfieldPlayers.TryFireLaser(playField.Players[0], spot, Direction8.Down));
        playField.Update(TickGameTime);

        Assert.DoesNotContain(playField.PlayfieldEntities.Progs, prog => prog.IsAlive());
        Assert.Single(playField.PlayfieldEntities.Skulls);
    }

    [Fact]
    public void ShootingAProgThatWasAFamilyMember_LeavesNoSkull()
    {
        var (playField, _) = CreateField();
        var bounds = playField.GetPlayfieldBounds();
        IntVector2 spot = new(bounds.X + 200, bounds.Y + 100);
        playField.PlayfieldEntities.Progs.Add(new Prog(TestEntityParams.Create(new Random(1)), spot, FamilyMemberKind.Daddy));

        Assert.True(playField.PlayfieldPlayers.TryFireLaser(playField.Players[0], spot, Direction8.Down));
        playField.Update(TickGameTime);

        Assert.Empty(playField.PlayfieldEntities.Skulls);
    }

    private static (PlayField PlayField, LivesCounter SecondLives) CreateField(PlayerProgChance playerProgChance = PlayerProgChance.Always)
    {
        var secondLives = new LivesCounter(3);
        var playField = new PlayFieldBuilder()
            .WithPlayerInvincible(false)
            .WithPlayerProgChance(playerProgChance)
            .WithSecondPlayer(new PlayerStateParams(new FakeInputSource(), secondLives, new ScoreBoard(0)))
            .Build();
        playField.SkipWaveStart();
        return (playField, secondLives);
    }

    private static Brain CreateBrain(IntVector2 position)
    {
        return new Brain(TestEntityParams.Create(new Random(5)), position, new BrainWaveParams(1, 40), FamilyList.FirstSlot);
    }

    private static (Player PlayerTwo, Brain Brain) PutBrainOnPlayerTwo(PlayField playField)
    {
        var playerTwo = playField.Players[1];
        var brain = CreateBrain(playerTwo.Position);
        playField.PlayfieldEntities.Brains.Add(brain);
        return (playerTwo, brain);
    }

    private static void MovePlayerOneFarAway(PlayField playField)
    {
        var bounds = playField.GetPlayfieldBounds();
        playField.Players[0].MoveTo(new IntVector2(bounds.X + 4, bounds.Y + 4));
    }

    private static void RunTicks(PlayField playField, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            playField.Update(TickGameTime);
    }
}
