using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Events;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     The field of a two-player simultaneous game (port only): both players on one wave, each with their own controls,
///     lasers and score. A player's laser cannot hurt the other player, and a player who dies comes back while the other
///     plays on.
/// </summary>
public sealed class SimultaneousTwoPlayerFieldTests
{
    private static readonly GameTime TickGameTime = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    [Fact]
    public void AOnePlayerField_HasOnlyPlayerOne()
    {
        var playField = new PlayFieldBuilder().Build();

        var player = Assert.Single(playField.Players);
        Assert.Equal(1, player.Number);
    }

    [Fact]
    public void ATwoPlayerField_HasPlayerTwo_StandingToTheRightOfPlayerOne()
    {
        var (playField, _) = CreateField();

        Assert.Equal(2, playField.Players.Count);
        Assert.Equal(1, playField.Players[0].Number);
        Assert.Equal(2, playField.Players[1].Number);
        Assert.Equal(playField.Players[0].Position.Y, playField.Players[1].Position.Y);
        Assert.True(playField.Players[1].Position.X > playField.Players[0].Position.X);
    }

    [Fact]
    public void PlayerTwo_MovesWithTheirOwnControls()
    {
        var (playField, _) = CreateField(secondInput: new FakeInputSource(new PlayerInputState(new IntVector2(1, 0), false)));
        playField.SkipWaveStart();
        var playerOneStart = playField.Players[0].Position;
        var playerTwoStart = playField.Players[1].Position;

        RunTicks(playField, 30);

        Assert.Equal(playerOneStart, playField.Players[0].Position);
        Assert.True(playField.Players[1].Position.X > playerTwoStart.X);
    }

    [Fact]
    public void PlayerTwo_FiresWithTheirOwnControls_AndTheLasersAreTheirs()
    {
        var (playField, _) = CreateField(secondInput: new FakeInputSource(new PlayerInputState(IntVector2.Zero, new IntVector2(0, -1), true)));
        playField.SkipWaveStart();

        RunTicks(playField, 4); // the first laser is due two arcade frames after the press is seen ($31D9)

        var lasers = playField.PlayfieldPlayers.GetActiveLasers().ToList();
        Assert.NotEmpty(lasers);
        Assert.All(lasers, laser => Assert.Same(playField.Players[1], playField.PlayfieldPlayers.GetLaserOwner(laser)));
        Assert.Empty(playField.PlayfieldPlayers.FirstPlayerState.LaserSlots);
    }

    [Fact]
    public void APlayersLaser_NeverHurtsTheOtherPlayer()
    {
        // Player 1 fires to the right, straight through player 2, and neither player is protected.
        var (playField, _) = CreateField(new FakeInputSource(new PlayerInputState(IntVector2.Zero, new IntVector2(1, 0), true)),
            isMortal: true);
        playField.SkipWaveStart();
        var playerOne = playField.Players[0];
        var playerTwo = playField.Players[1];

        var shotsFired = 0;
        for (var tick = 0; tick < 60; tick++)
        {
            playField.Update(TickGameTime);
            if (playerOne.FiredLaserThisUpdate)
                shotsFired++;
        }

        Assert.True(shotsFired > 0);
        Assert.True(playerTwo.IsAlive());
        Assert.True(playerOne.IsAlive());
    }

    [Fact]
    public void ARobotKilledByPlayerTwosLaser_IsScoredToPlayerTwo()
    {
        var (playField, secondScoreBoard) = CreateField();
        playField.SkipWaveStart();
        var bounds = playField.GetPlayfieldBounds();
        IntVector2 spot = new(bounds.X + 200, bounds.Y + 100);
        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), spot, 15);
        playField.PlayfieldEntities.Grunts.Add(grunt);

        Assert.True(playField.PlayfieldPlayers.TryFireLaser(playField.Players[1], spot, Direction8.Down));
        playField.Update(TickGameTime);

        Assert.Equal(EntityLifeState.Dead, grunt.LifeState);
        Assert.Equal(ScoreValues.Grunt, secondScoreBoard.Score);
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
    }

    [Fact]
    public void AFamilyMemberRescuedByPlayerTwo_IsCountedAndScoredForPlayerTwo()
    {
        var (playField, secondScoreBoard) = CreateField();
        playField.SkipWaveStart();
        var familyMember = new FamilyMember(TestEntityParams.Create(new Random(1)), playField.Players[1].Position, FamilyMemberKind.Mommy);
        playField.PlayfieldEntities.FamilyList.Add(familyMember);

        playField.Update(TickGameTime);

        Assert.False(familyMember.IsGraspable());
        Assert.Equal(ScoreValues.RescueBonus(1), secondScoreBoard.Score);
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
    }

    [Fact]
    public void ADeadPlayer_ComesBackAtTheirStartAfterAWait_ProtectedForAWhile_WhileTheOtherPlaysOn()
    {
        var (playField, _) = CreateField(isMortal: true);
        playField.SkipWaveStart();
        var playerTwo = playField.Players[1];
        var start = playerTwo.Position;

        playerTwo.Kill();

        Assert.True(playerTwo.IsDying());
        Assert.False(playField.RobotsFrozen());
        Assert.True(playField.Players[0].IsAlive());

        for (var tick = 0; tick < 1000 && !playerTwo.IsDead(); tick++)
            playField.Update(TickGameTime);
        Assert.True(playerTwo.IsDead());

        RunTicks(playField, PlayerTuning.RejoinDelayTicks - 1);
        Assert.True(playerTwo.IsDead());

        playField.Update(TickGameTime);
        Assert.True(playerTwo.IsAlive());
        Assert.Equal(start, playerTwo.Position);
        Assert.True(playerTwo.IsInvincible());
        Assert.Equal(2, playerTwo.Lives);
    }

    [Fact]
    public void ADeadPlayer_ComesBackProtected_WhenTheOtherPlayerIsNotOnTheFieldEither()
    {
        var (playField, _) = CreateField(isMortal: true);
        playField.SkipWaveStart();
        var playerOne = playField.Players[0];
        var playerTwo = playField.Players[1];

        playerTwo.Kill();
        for (var tick = 0; tick < 1000 && !playerTwo.IsDead(); tick++)
            playField.Update(TickGameTime);
        playerOne.Kill();

        for (var tick = 0; tick < 1000 && !playerTwo.IsAlive(); tick++)
            playField.Update(TickGameTime);

        Assert.True(playerTwo.IsAlive());
        Assert.False(playerOne.IsAlive());
        Assert.True(playerTwo.IsInvincible());
    }

    [Fact]
    public void WhenBothPlayersDieAtOnce_EveryRobotStays_AndEachPlayerComesBackProtected()
    {
        var (playField, _) = CreateField(isMortal: true);
        playField.SkipWaveStart();
        var bounds = playField.GetPlayfieldBounds();
        Grunt[] grunts =
        [
            new(TestEntityParams.Create(new Random(1)), new IntVector2(bounds.X + 20, bounds.Y + 20), 15),
            new(TestEntityParams.Create(new Random(2)), new IntVector2(bounds.X + 200, bounds.Y + 20), 15)
        ];
        foreach (var grunt in grunts)
            playField.PlayfieldEntities.Grunts.Add(grunt);

        foreach (var player in playField.Players)
            player.Kill();

        for (var tick = 0; tick < 1000 && !playField.Players.Any(player => player.IsAlive()); tick++)
            playField.Update(TickGameTime);

        Assert.All(playField.Players, player => Assert.True(player.IsAlive() && player.IsInvincible()));
        Assert.All(grunts, grunt => Assert.True(grunt.IsAlive()));
        Assert.All(grunts, grunt => Assert.Contains(grunt, playField.PlayfieldEntities.Grunts));
    }

    [Fact]
    public void APlayerWithNoLivesLeft_StaysOut_WhileTheOtherPlaysOn()
    {
        var (playField, _) = CreateField(isMortal: true, secondLives: 1);
        playField.SkipWaveStart();
        var playerTwo = playField.Players[1];

        playerTwo.Kill();
        RunTicks(playField, 1000);

        Assert.True(playerTwo.IsDead());
        Assert.Equal(0, playerTwo.Lives);
        Assert.True(playField.Players[0].IsAlive());
    }

    [Fact]
    public void ADeath_DoesNotFreezeTheGame_SoTheOtherPlayerKeepsMoving()
    {
        // With one player a death freezes everything for a moment; with two the other player plays on.
        var (playField, _) = CreateField(new FakeInputSource(new PlayerInputState(new IntVector2(-1, 0), false)), isMortal: true);
        playField.SkipWaveStart();
        var playerOne = playField.Players[0];
        var playerTwo = playField.Players[1];
        playField.PlayfieldEntities.Electrodes.Add(new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, playerTwo.Position));

        playField.Update(TickGameTime);
        Assert.True(playerTwo.IsDying());
        var xAfterDeath = playerOne.Position.X;

        RunTicks(playField, PlayerTuning.HitStopTicks);

        Assert.True(playerOne.Position.X < xAfterDeath);
    }

    [Fact]
    public void ARobot_GoesForTheNearerLivingPlayer()
    {
        var (playField, _) = CreateField(isMortal: true);
        playField.SkipWaveStart();
        var playerOne = playField.Players[0];
        var playerTwo = playField.Players[1];
        var bounds = playField.GetPlayfieldBounds();
        IntVector2 leftOfBoth = new(bounds.Left, playerOne.Position.Y);
        IntVector2 rightOfBoth = new(bounds.Right, playerTwo.Position.Y);

        Assert.Equal(playerOne.Position, playField.PlayfieldPlayers.GetNearestPlayerPosition(leftOfBoth));
        Assert.Equal(playerTwo.Position, playField.PlayfieldPlayers.GetNearestPlayerPosition(rightOfBoth));

        playerTwo.Kill();

        Assert.Equal(playerOne.Position, playField.PlayfieldPlayers.GetNearestPlayerPosition(rightOfBoth));
    }

    [Fact]
    public void ARobotOnAOnePlayerField_GoesForThatPlayer()
    {
        var playField = new PlayFieldBuilder().Build();

        Assert.Equal(playField.Player.Position, playField.PlayfieldPlayers.GetNearestPlayerPosition(new IntVector2(0, 0)));
    }

    /// <summary>Builds an empty two-player field.</summary>
    /// <param name="firstInput">Player 1's controls, or none pushed.</param>
    /// <param name="secondInput">Player 2's controls, or none pushed.</param>
    /// <param name="isMortal">True when the players can be killed.</param>
    /// <param name="secondLives">Player 2's lives.</param>
    /// <returns>The field, and player 2's score board.</returns>
    private static (PlayField PlayField, ScoreBoard SecondScoreBoard) CreateField(IPlayerInputSource? firstInput = null,
        IPlayerInputSource? secondInput = null, bool isMortal = false, int secondLives = 3)
    {
        var secondScoreBoard = new ScoreBoard(0);
        var playField = new PlayFieldBuilder()
            .WithInput(firstInput ?? new FakeInputSource())
            .WithPlayerInvincible(!isMortal)
            .WithSecondPlayer(new PlayerStateParams(secondInput ?? new FakeInputSource(), new LivesCounter(secondLives), secondScoreBoard))
            .Build();
        return (playField, secondScoreBoard);
    }

    private static void RunTicks(PlayField playField, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            playField.Update(TickGameTime);
    }
}
