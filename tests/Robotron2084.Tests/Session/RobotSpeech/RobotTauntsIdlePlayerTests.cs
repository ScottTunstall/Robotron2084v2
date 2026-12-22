using Microsoft.Xna.Framework;
using Robotron2084.Audio.Models;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Events.Models;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Session.RobotSpeech;
using Robotron2084.Waves.Models;
using Xunit;

using static Robotron2084.Audio.Models.BerzerkWord;

namespace Robotron2084.Tests.Session.RobotSpeech;

/// <summary>
///     The robots say CHICKEN, FIGHT LIKE A ROBOT when no player has killed a robot, destroyed an electrode or rescued anyone for
///     ten seconds, once half of the wave's robots are gone.
/// </summary>
public sealed class RobotTauntsIdlePlayerTests
{
    private const int ShortestTicksBetweenTaunts = 30 * ArcadeClock.PortTicksPerSecond;
    private const int LongestTicksBetweenTaunts = 40 * ArcadeClock.PortTicksPerSecond;

    /// <summary>The robots each wave starts with.</summary>
    private const int GruntCount = 5;

    private const int IdleTicks = 10 * ArcadeClock.PortTicksPerSecond;

    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));
    private readonly List<IReadOnlyList<BerzerkWord>> _saidSentences = [];
    private readonly RobotTaunts _robotTaunts;
    private bool _isSpeechBusy;

    public RobotTauntsIdlePlayerTests()
    {
        _robotTaunts = new RobotTaunts(new Random(1), () => _isSpeechBusy, () => false, (_, _, words) => _saidSentences.Add(words));
    }

    [Theory]
    [InlineData(GameMode.OnePlayer, Chicken)]
    [InlineData(GameMode.TwoPlayerAlternate, Chicken)]
    [InlineData(GameMode.TwoPlayerSimultaneous, Chickens)]
    public void ItIsSaidAfterTenIdleSeconds_AndNotBefore(GameMode gameMode, BerzerkWord expectedWord)
    {
        var playField = CreateLiveField();
        var gameSession = CreateGame(gameMode);

        Tick(gameSession, playField, IdleTicks - 1);
        Assert.Equal(0, CountFightLikeARobot());

        Tick(gameSession, playField, 1);
        Assert.Equal([expectedWord, Pause, Fight, Like, A, Robot], _saidSentences[^1]);
    }

    [Fact]
    public void ItIsSaidAgainThirtyToFortySecondsLater_WithTheOtherTauntsInBetween()
    {
        var playField = CreateLiveField();
        var gameSession = CreateGame();
        List<int> gapsInTicks = [];
        TickUntilSaidAgain(gameSession, playField);

        for (var gap = 0; gap < 50; gap++)
            gapsInTicks.Add(TickUntilSaidAgain(gameSession, playField));

        Assert.All(gapsInTicks, ticks => Assert.InRange(ticks, ShortestTicksBetweenTaunts, LongestTicksBetweenTaunts));
        Assert.True(gapsInTicks.Distinct().Count() > 25, "the gaps should vary");
        Assert.True(_saidSentences.Count > CountFightLikeARobot() * 2, $"only {_saidSentences.Count} taunts");
    }

    [Fact]
    public void AKillOrARescueDoesNotBringTheNextOneForward()
    {
        var playField = CreateLiveField();
        var gameSession = CreateGame();
        TickUntilSaidAgain(gameSession, playField);

        _robotTaunts.RecordPlayerAction();

        Assert.InRange(TickUntilSaidAgain(gameSession, playField), ShortestTicksBetweenTaunts, LongestTicksBetweenTaunts);
    }

    [Fact]
    public void HoweverLongAgoItWasSaid_ThePlayerMustHaveBeenIdleForTenSeconds()
    {
        var playField = CreateLiveField();
        var gameSession = CreateGame();
        TickUntilSaidAgain(gameSession, playField);
        for (var tick = 0; tick < LongestTicksBetweenTaunts; tick++)
        {
            _robotTaunts.RecordPlayerAction();
            Tick(gameSession, playField, 1);
        }

        Assert.Equal(1, CountFightLikeARobot());

        _robotTaunts.RecordPlayerAction();
        Assert.Equal(IdleTicks, TickUntilSaidAgain(gameSession, playField));
    }

    [Theory]
    [InlineData(GameEventKind.FamilyMemberRescued, null, true)]
    [InlineData(GameEventKind.PlayerKilledEnemy, EnemyKind.Grunt, true)]
    [InlineData(GameEventKind.PlayerKilledEnemy, EnemyKind.Prog, true)]
    [InlineData(GameEventKind.PlayerKilledEnemy, EnemyKind.Electrode, true)]
    [InlineData(GameEventKind.PlayerKilledEnemy, EnemyKind.Spark, false)]
    [InlineData(GameEventKind.PlayerKilledEnemy, EnemyKind.TankShell, false)]
    [InlineData(GameEventKind.PlayerKilledEnemy, EnemyKind.CruiseMissile, false)]
    [InlineData(GameEventKind.EnemyKilled, EnemyKind.Grunt, false)]
    [InlineData(GameEventKind.HulkKnockedBack, null, false)]
    [InlineData(GameEventKind.FamilyMemberKilled, null, false)]
    public void OnlyAKillOrARescueByAPlayerStartsTheTenSecondsAgain(GameEventKind gameEventKind, EnemyKind? enemyKind, bool isUseful)
    {
        var playField = CreateLiveField();
        var gameSession = CreateGame();
        Tick(gameSession, playField, IdleTicks - 1);

        new PlayerActionSpeechListener(_robotTaunts).Handle(new GameEvent(gameEventKind, IntVector2.Zero, enemyKind));
        Tick(gameSession, playField, IdleTicks - 1);

        Assert.Equal(isUseful ? 0 : 1, CountFightLikeARobot());
    }

    [Fact]
    public void ItIsStillSaid_WithNobodyLeftToRescue()
    {
        var playField = CreateLiveField();
        playField.PlayfieldEntities.FamilyList[0].Kill();

        Tick(CreateGame(), playField, IdleTicks * 3);

        Assert.Equal(1, CountFightLikeARobot());
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    public void ItIsOnlySaid_OnceHalfTheRobotsAreGone(int gruntsKilled, bool isSaid)
    {
        var playField = CreateLiveField(gruntsKilled);

        Tick(CreateGame(), playField, IdleTicks);

        Assert.Equal(isSaid ? 1 : 0, CountFightLikeARobot());
    }

    [Fact]
    public void OnALaterLife_HalfIsOfTheRobotsTheWaveStartedWith()
    {
        var playField = CreateLiveField(0);
        var gameSession = CreateGame();
        gameSession.GetCurrent().RecordRobotsOnField(GruntCount * 2);

        Tick(gameSession, playField, IdleTicks);

        Assert.Equal(1, CountFightLikeARobot());
    }

    [Fact]
    public void ItWaitsForWhatIsBeingSaidToFinish()
    {
        var playField = CreateLiveField();
        var gameSession = CreateGame();
        _isSpeechBusy = true;
        Tick(gameSession, playField, IdleTicks + 30);
        Assert.Empty(_saidSentences);

        _isSpeechBusy = false;
        Tick(gameSession, playField, 1);

        Assert.Equal(1, CountFightLikeARobot());
    }

    [Fact]
    public void TheTenSecondsStartAgain_WhenTheRobotsMayNotMove()
    {
        var playField = CreateLiveField();
        var gameSession = CreateGame();
        Tick(gameSession, playField, IdleTicks - 1);

        Tick(gameSession, CreateField(), 1);
        Tick(gameSession, playField, IdleTicks - 1);

        Assert.Equal(0, CountFightLikeARobot());
    }

    private int CountFightLikeARobot()
    {
        return _saidSentences.Count(sentence => sentence.Contains(Fight));
    }

    /// <summary>Moves the taunts on until the line is said once more, or gives up after longer than that should take.</summary>
    /// <returns>How many ticks it took.</returns>
    private int TickUntilSaidAgain(GameSession gameSession, PlayField playField)
    {
        var timesSaid = CountFightLikeARobot();
        var ticks = 0;
        while (CountFightLikeARobot() == timesSaid && ticks <= LongestTicksBetweenTaunts)
        {
            Tick(gameSession, playField, 1);
            ticks++;
        }

        return ticks;
    }

    private void Tick(GameSession gameSession, PlayField playField, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            _robotTaunts.Tick(gameSession, playField);
    }

    private static GameSession CreateGame(GameMode gameMode = GameMode.OnePlayer)
    {
        return GameSession.CreateNewGame(gameMode, new FakeInputSource(), new FakeInputSource());
    }

    private static PlayField CreateField()
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(1, GruntCount, MommyCount: 1, EnableBerzerkSpeak: true)).WithSeed(1).Build();
    }

    /// <summary>Makes a field on which the robots may move, with some of its grunts already killed: by default, enough for the line to be said.</summary>
    private static PlayField CreateLiveField(int gruntsKilled = GruntCount - 1)
    {
        var playField = CreateField();
        for (var tick = 0; tick < WaveStartTicks.UntilLive(playField); tick++)
            playField.Update(OneTick);

        Assert.False(playField.RobotsFrozen());
        foreach (var grunt in playField.PlayfieldEntities.Grunts.Take(gruntsKilled).ToList())
            grunt.Kill();

        return playField;
    }
}
