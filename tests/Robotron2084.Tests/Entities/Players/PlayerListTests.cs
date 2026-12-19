using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Xunit;

namespace Robotron2084.Tests.Entities.Players;

/// <summary>The players, and the questions about them that the field asks, collisions included.</summary>
public sealed class PlayerListTests
{
    private static readonly GameTime OneTickGameTime = new(TimeSpan.Zero, TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60));

    [Fact]
    public void GetAlivePlayers_LeavesOutTheDyingAndTheDead()
    {
        var alivePlayer = CreatePlayer(new IntVector2(100, 100));
        var dyingPlayer = CreateDyingPlayer(new IntVector2(200, 100));
        var deadPlayer = CreateDeadPlayer(new IntVector2(300, 100));
        PlayerList players = [alivePlayer, dyingPlayer, deadPlayer];

        Assert.Equal([alivePlayer], players.GetAlivePlayers());
    }

    [Fact]
    public void GetDyingPlayers_ListsOnlyThoseWhoHaveBegunToDie()
    {
        var alivePlayer = CreatePlayer(new IntVector2(100, 100));
        var dyingPlayer = CreateDyingPlayer(new IntVector2(200, 100));
        var deadPlayer = CreateDeadPlayer(new IntVector2(300, 100));
        PlayerList players = [alivePlayer, dyingPlayer, deadPlayer];

        Assert.Equal([dyingPlayer], players.GetDyingPlayers());
    }

    [Fact]
    public void AInvinciblePlayer_IsInvincible_AndCannotBeHurt()
    {
        var alivePlayer = CreatePlayer(new IntVector2(100, 100));
        var protectedPlayer = CreatePlayer(new IntVector2(200, 100));
        protectedPlayer.ProtectAfterDeath();
        var dyingPlayer = CreateDyingPlayer(new IntVector2(300, 100));
        PlayerList players = [alivePlayer, protectedPlayer, dyingPlayer];

        Assert.Equal([alivePlayer], players.GetPlayersThatCanBeHurt());
        Assert.Equal([protectedPlayer], players.GetInvinciblePlayers());
    }

    [Fact]
    public void GetPlayersWithNoLivesRemaining_ListsThoseWithNoLivesLeft_AliveOrNot()
    {
        var playerWithLives = CreatePlayer(new IntVector2(100, 100), 3);
        var alivePlayerWithoutLives = CreatePlayer(new IntVector2(200, 100), 0);
        var dyingPlayerWithoutLives = CreateDyingPlayer(new IntVector2(300, 100), 1);
        PlayerList players = [playerWithLives, alivePlayerWithoutLives, dyingPlayerWithoutLives];

        Assert.Equal([alivePlayerWithoutLives, dyingPlayerWithoutLives], players.GetPlayersWithNoLivesRemaining());
    }

    [Fact]
    public void GetDeadPlayersWithNoLivesRemaining_ListsOnlyTheDeadWithNoLivesLeft()
    {
        var deadPlayerWithLives = CreateDeadPlayer(new IntVector2(100, 100), 2);
        var deadPlayerWithoutLives = CreateDeadPlayer(new IntVector2(200, 100), 0);
        var alivePlayerWithoutLives = CreatePlayer(new IntVector2(300, 100), 0);
        PlayerList players = [deadPlayerWithLives, deadPlayerWithoutLives, alivePlayerWithoutLives];

        Assert.Equal([deadPlayerWithoutLives], players.GetDeadPlayersWithNoLivesRemaining());
    }

    [Fact]
    public void GetNearestPlayers_GivesTheOneNearest_ByStraightLineDistance()
    {
        var nearPlayer = CreatePlayer(new IntVector2(100, 100));
        var farPlayer = CreatePlayer(new IntVector2(300, 100));
        PlayerList players = [farPlayer, nearPlayer];

        Assert.Equal([nearPlayer], players.GetNearestPlayers(new IntVector2(120, 100)));
    }

    [Fact]
    public void GetNearestPlayers_GivesEveryPlayerTiedForNearest_InListOrder()
    {
        var leftPlayer = CreatePlayer(new IntVector2(100, 100));
        var rightPlayer = CreatePlayer(new IntVector2(300, 100));
        PlayerList players = [leftPlayer, rightPlayer];

        Assert.Equal([leftPlayer, rightPlayer], players.GetNearestPlayers(new IntVector2(200, 100)));
    }

    [Fact]
    public void GetNearestPlayers_OfAnEmptyList_IsEmpty()
    {
        Assert.Empty(new PlayerList().GetNearestPlayers(new IntVector2(200, 100)));
    }

    [Fact]
    public void HasAnotherInDeathFade_IsTrueOnlyWhenAPlayerOtherThanTheOneGivenIsFading()
    {
        var fadingPlayer = CreateFadingPlayer(new IntVector2(100, 100));
        var alivePlayer = CreatePlayer(new IntVector2(300, 100));
        PlayerList players = [fadingPlayer, alivePlayer];

        Assert.True(players.HasAnotherInDeathFade(alivePlayer));
        Assert.False(players.HasAnotherInDeathFade(fadingPlayer));
        Assert.False(new PlayerList { alivePlayer }.HasAnotherInDeathFade(fadingPlayer));
    }

    [Fact]
    public void GetElectrodeHits_GivesOnlyPlayersWhoCanBeHurt()
    {
        var playerOnElectrode = CreatePlayer(new IntVector2(100, 100));
        var protectedPlayerOnElectrode = CreatePlayer(new IntVector2(100, 100));
        protectedPlayerOnElectrode.ProtectAfterDeath();
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(100, 100));
        PlayerList players = [playerOnElectrode, protectedPlayerOnElectrode];

        var hit = Assert.Single(players.GetElectrodeHits([electrode]));

        Assert.Same(playerOnElectrode, hit.Player);
        Assert.Same(electrode, hit.Electrode);
    }

    [Fact]
    public void GetEnemiesTouchingInvinciblePlayers_GivesTheEnemiesThatDie_ButNotTheHulk()
    {
        var protectedPlayer = CreatePlayer(new IntVector2(100, 100));
        protectedPlayer.ProtectAfterDeath();
        var unprotectedPlayer = CreatePlayer(new IntVector2(400, 100));
        var playfieldEntities = new PlayfieldEntities(new NoEntityUpdateAndDraw());
        var grunt = CreateGrunt(new IntVector2(100, 100));
        playfieldEntities.Grunts.Add(grunt);
        playfieldEntities.Grunts.Add(CreateGrunt(new IntVector2(400, 100)));
        playfieldEntities.Hulks.Add(new Hulk(TestEntityParams.Create(new Random(1)), new IntVector2(100, 100), 2, () => IntVector2.Zero));
        PlayerList players = [protectedPlayer, unprotectedPlayer];

        var touch = Assert.Single(players.GetEnemiesTouchingInvinciblePlayers(playfieldEntities));

        Assert.Same(grunt, touch.Enemy);
        Assert.Equal(EnemyKind.Grunt, touch.EnemyKindRow.Kind);
        Assert.Same(protectedPlayer, touch.Player);
    }

    [Fact]
    public void GetDeadlyTouches_GivesTheFirstDeadlyThingTouchingEachPlayerWhoCanBeHurt()
    {
        var player = CreatePlayer(new IntVector2(100, 100));
        var protectedPlayer = CreatePlayer(new IntVector2(400, 100));
        protectedPlayer.ProtectAfterDeath();
        var playfieldEntities = new PlayfieldEntities(new NoEntityUpdateAndDraw());
        var grunt = CreateGrunt(new IntVector2(100, 100));
        playfieldEntities.Grunts.Add(grunt);
        playfieldEntities.Grunts.Add(CreateGrunt(new IntVector2(400, 100)));
        PlayerList players = [player, protectedPlayer];

        var touch = Assert.Single(players.GetDeadlyTouches(playfieldEntities));

        Assert.Same(grunt, touch.DeadEntity);
        Assert.Same(player, touch.Player);
    }

    private static Grunt CreateGrunt(IntVector2 position)
    {
        return new Grunt(TestEntityParams.Create(new Random(1)), position, 15);
    }

    private static Player CreatePlayer(IntVector2 position, int lives = 3)
    {
        return new Player(TestEntityParams.Create(new Random(1)), position, new LivesCounter(lives)) { InvincibleForTesting = false };
    }

    private static Player CreateDyingPlayer(IntVector2 position, int lives = 3)
    {
        var player = CreatePlayer(position, lives);
        player.StartDeathForTesting();
        return player;
    }

    private static Player CreateDeadPlayer(IntVector2 position, int lives = 3)
    {
        var player = CreatePlayer(position, lives);
        player.TakeOutOfPlay();
        return player;
    }

    private static Player CreateFadingPlayer(IntVector2 position)
    {
        var playField = new PlayFieldBuilder().Build();
        var player = CreateDyingPlayer(position);
        for (var tick = 0; tick < 2000 && !player.IsInDeathFade(); tick++)
            player.Update(OneTickGameTime, playField);

        Assert.True(player.IsInDeathFade(), "the player's death never reached its fade");
        return player;
    }
}
