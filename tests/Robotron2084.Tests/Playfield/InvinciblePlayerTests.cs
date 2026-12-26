using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Enforcers;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Persistence;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States.Gameplay;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     A player coming back from a death is protected for three seconds (port only). A robot or an electrode that touches them dies,
///     apart from a hulk.
/// </summary>
public sealed class InvinciblePlayerTests
{
    private static readonly GameTime TickGameTime = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    [Fact]
    public void AGruntWalkingIntoAInvinciblePlayer_Dies_AndIsScoredToThatPlayer()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), playField.Player.Position, 15);
        playField.PlayfieldEntities.Grunts.Add(grunt);

        playField.Update(TickGameTime);

        Assert.Equal(EntityLifeState.Dead, grunt.LifeState);
        Assert.Equal(ScoreValues.Grunt, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
        Assert.True(playField.Player.IsAlive());
    }

    [Fact]
    public void ABerzerkRobotWalkingIntoAInvinciblePlayer_Dies()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var berzerkRobot = new BerzerkRobot(TestEntityParams.Create(new Random(1)), playField.Player.Position);
        playField.PlayfieldEntities.BerzerkRobots.Add(berzerkRobot);

        playField.Update(TickGameTime);

        Assert.False(berzerkRobot.IsAlive());
        Assert.True(playField.Player.IsAlive());
    }

    [Fact]
    public void AnEnforcerTouchingAInvinciblePlayer_Dies_AndIsScoredToThatPlayer()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var enforcer = new Enforcer(TestEntityParams.Create(new Random(1)), playField.Player.Position, 24);
        playField.PlayfieldEntities.Enforcers.Add(enforcer);

        playField.Update(TickGameTime);

        Assert.False(enforcer.IsAlive());
        Assert.Equal(ScoreValues.Enforcer, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
        Assert.True(playField.Player.IsAlive());
    }

    [Fact]
    public void AnElectrodeTouchingAInvinciblePlayer_Dies_AndThePlayerLives()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, playField.Player.Position);
        playField.PlayfieldEntities.Electrodes.Add(electrode);

        playField.Update(TickGameTime);

        Assert.False(electrode.IsAlive());
        Assert.True(playField.Player.IsAlive());
    }

    [Fact]
    public void ASpheroidTouchingAInvinciblePlayer_Dies()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var spheroid = new Spheroid(TestEntityParams.Create(new Random(1)), playField.Player.Position, 10, 24);
        playField.PlayfieldEntities.Spheroids.Add(spheroid);

        playField.Update(TickGameTime);

        Assert.False(spheroid.IsAlive());
        Assert.True(playField.Player.IsAlive());
    }

    [Fact]
    public void AQuarkTouchingAInvinciblePlayer_Dies()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var quark = new Quark(TestEntityParams.Create(new Random(4)), playField.Player.Position, new QuarkWaveParams(10, 1));
        playField.PlayfieldEntities.Quarks.Add(quark);

        playField.Update(TickGameTime);

        Assert.False(quark.IsAlive());
        Assert.True(playField.Player.IsAlive());
    }

    [Fact]
    public void ATankTouchingAInvinciblePlayer_Dies()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var tank = new Tank(TestEntityParams.Create(new Random(1)), playField.Player.Position, 10, true);
        playField.PlayfieldEntities.Tanks.Add(tank);

        playField.Update(TickGameTime);

        Assert.False(tank.IsAlive());
        Assert.True(playField.Player.IsAlive());
    }

    [Fact]
    public void EveryKindButTheHulkTheHunterKillerAndTheShots_DiesTouchingAInvinciblePlayer()
    {
        EnemyKind[] spared =
        [
            EnemyKind.Hulk, EnemyKind.Spark, EnemyKind.TankShell, EnemyKind.CruiseMissile, EnemyKind.EvilOtto, EnemyKind.HunterKiller,
            EnemyKind.HunterKillerLaser
        ];

        foreach (var enemyKindRow in EnemyKinds.All)
            Assert.Equal(!spared.Contains(enemyKindRow.Kind), enemyKindRow.DiesTouchingInvinciblePlayer);
    }

    [Fact]
    public void AHulkWalkingIntoAInvinciblePlayer_IsNotHarmed_AndNeitherIsThePlayer()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var hulk = new Hulk(TestEntityParams.Create(new Random(7)), playField.Player.Position, 8, static () => IntVector2.Zero);
        playField.PlayfieldEntities.Hulks.Add(hulk);

        playField.Update(TickGameTime);

        Assert.True(hulk.IsAlive());
        Assert.True(playField.Player.IsAlive());
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
    }

    [Fact]
    public void TheProtectionLastsThreeSeconds_ThenAGruntKillsThePlayerAgain()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();

        RunTicks(playField, PlayerTuning.PlayerInvincibilitySeconds * ArcadeClock.PortTicksPerSecond - 1);
        Assert.True(playField.Player.IsInvincible());

        playField.Update(TickGameTime);
        Assert.False(playField.Player.IsInvincible());

        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), playField.Player.Position, 15);
        playField.PlayfieldEntities.Grunts.Add(grunt);
        playField.Update(TickGameTime);

        Assert.True(playField.Player.IsDying());
        Assert.True(grunt.IsAlive());
    }

    [Fact]
    public void AInvinciblePlayer_Blinks_ShownThenHidden_FifteenTimesASecond()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();
        var blinkTicks = PlayerTuning.InvincibilityFlickerVisibleTicks + PlayerTuning.InvincibilityFlickerHiddenTicks;

        var hidden = new List<bool>();
        for (var tick = 0; tick < blinkTicks * 3; tick++)
        {
            playField.Update(TickGameTime);
            hidden.Add(playField.Player.IsHiddenByBlink());
        }

        Assert.Equal(ArcadeClock.PortTicksPerSecond / 15, blinkTicks);
        Assert.Equal(blinkTicks * 3 / 2, hidden.Count(isHidden => isHidden));
        for (var tick = blinkTicks; tick < hidden.Count; tick++)
            Assert.Equal(hidden[tick - blinkTicks], hidden[tick]);
    }

    [Fact]
    public void TheBlinkingStops_JustWhenThePlayerCanBeKilledAgain()
    {
        var playField = CreateLiveField();
        playField.Player.ProtectAfterDeath();

        var lastHiddenTick = -1;
        var tick = 0;
        for (; playField.Player.IsInvincible(); tick++)
        {
            Assert.DoesNotContain(playField.Player, playField.Players.GetPlayersThatCanBeHurt());
            playField.Update(TickGameTime);
            if (playField.Player.IsHiddenByBlink())
                lastHiddenTick = tick;
        }

        // It blinked right up to the end of the protection, and never once it was over.
        Assert.True(lastHiddenTick >= tick - 1 - PlayerTuning.InvincibilityFlickerVisibleTicks);
        Assert.Contains(playField.Player, playField.Players.GetPlayersThatCanBeHurt());
        for (var after = 0; after < 30; after++)
        {
            playField.Update(TickGameTime);
            Assert.False(playField.Player.IsHiddenByBlink());
        }
    }

    [Fact]
    public void TheProtectionOnlyCountsDownOnceThePlayerCanMove()
    {
        var playField = new PlayFieldBuilder().WithPlayerInvincible(false).Build();
        playField.Player.ProtectAfterDeath();

        RunTicks(playField, 30);
        Assert.False(playField.IsLive());

        playField.SkipWaveStart();
        RunTicks(playField, PlayerTuning.PlayerInvincibilityTicks - 1);

        Assert.True(playField.Player.IsInvincible());
    }

    [Fact]
    public void AFreshWave_StartsUnprotected()
    {
        var gameSession = GameSession.CreateNewGame(new FakeInputSource(), 1);

        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);

        Assert.False(playingState.GetPlayField().Player.IsInvincible());
    }

    [Theory]
    [InlineData(GameMode.OnePlayer, GameStyle.Classic)]
    [InlineData(GameMode.OnePlayer, GameStyle.Extended)]
    [InlineData(GameMode.TwoPlayerAlternate, GameStyle.Classic)]
    [InlineData(GameMode.TwoPlayerAlternate, GameStyle.Extended)]
    public void ALifeThatCarriesOnTheWaveThePlayerDiedOn_StartsUnprotected_AndDoesNotBlink(GameMode gameMode, GameStyle gameStyle)
    {
        // A death leaves what was left of the wave on the player's slot, for their next life to carry on.
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        var gameSession = GameSession.CreateNewGame(gameMode, new FakeInputSource(), new FakeInputSource(), gameSettings: gameSettings);
        gameSession.GetCurrent().SavedWaveParams = new WaveParams(1, GruntCount: 3);

        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);

        Assert.False(playingState.GetPlayField().Player.IsInvincible());
        Assert.False(playingState.GetPlayField().Player.IsHiddenByBlink());
    }

    private static PlayField CreateLiveField()
    {
        var playField = new PlayFieldBuilder().WithPlayerInvincible(false).Build();
        playField.SkipWaveStart();
        return playField;
    }

    private static void RunTicks(PlayField playField, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            playField.Update(TickGameTime);
    }
}
