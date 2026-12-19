using Robotron2084.Audio.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Session.RobotSpeech;
using Robotron2084.Waves.Models;
using Xunit;

using static Robotron2084.Audio.Models.BerzerkWord;

namespace Robotron2084.Tests.Session.RobotSpeech;

/// <summary>
///     The robots call the players chickens during the wave once the whole family is dead and none of it was rescued, and tell
///     them to fight like a robot once few robots are left.
/// </summary>
public sealed class RobotTauntsWholeFamilyLostTests
{
    /// <summary>The family on each field.</summary>
    private const int FamilyCount = 2;

    /// <summary>More robots than there can be for CHICKEN, FIGHT LIKE A ROBOT.</summary>
    private const int ManyRobots = RobotTaunts.FewRobotsLeft + 1;

    /// <summary>How many taunts each test picks: enough for the shares to settle.</summary>
    private const int Taunts = 2000;

    [Theory]
    [InlineData(GameMode.OnePlayer, Chicken)]
    [InlineData(GameMode.TwoPlayerAlternate, Chicken)]
    [InlineData(GameMode.TwoPlayerSimultaneous, Chickens)]
    public void WithManyRobotsLeft_AboutHalfTheTauntsCallThemChickens(GameMode gameMode, BerzerkWord expectedWord)
    {
        var playField = CreateField(ManyRobots);
        KillFamily(playField, FamilyCount);

        var sentences = PickSentences(CreateGame(gameMode), playField);

        var chickenCalls = sentences.Where(RobotTaunts.IsChickenCall).ToList();
        Assert.InRange(chickenCalls.Count, Taunts * 45 / 100, Taunts * 55 / 100);
        Assert.All(chickenCalls, sentence => Assert.Contains(expectedWord, sentence));
        Assert.DoesNotContain(sentences, sentence => sentence.Contains(Fight));
    }

    [Theory]
    [InlineData(GameMode.OnePlayer, Chicken, 0)]
    [InlineData(GameMode.TwoPlayerAlternate, Chicken, 0)]
    [InlineData(GameMode.TwoPlayerSimultaneous, Chickens, 0)]
    [InlineData(GameMode.OnePlayer, Chicken, 9)]
    public void WithFewRobotsLeft_AboutHalfTheTauntsAreFightLikeARobot_HoweverManyHulksThereAre(GameMode gameMode, BerzerkWord expectedWord, int hulkCount)
    {
        var playField = CreateField(RobotTaunts.FewRobotsLeft, hulkCount);
        KillFamily(playField, FamilyCount);

        var sentences = PickSentences(CreateGame(gameMode), playField);

        var fightLikeARobotCount = sentences.Count(sentence => sentence.SequenceEqual([expectedWord, Pause, Fight, Like, A, Robot]));
        Assert.InRange(fightLikeARobotCount, Taunts * 45 / 100, Taunts * 55 / 100);
        Assert.Contains(sentences, sentence => RobotTaunts.IsChickenCall(sentence) && !sentence.Contains(Fight));
        Assert.Contains(sentences, sentence => !RobotTaunts.IsChickenCall(sentence));
    }

    [Theory]
    [InlineData(ManyRobots)]
    [InlineData(RobotTaunts.FewRobotsLeft)]
    public void WithSomeoneStillAlive_NobodyIsAChicken(int gruntCount)
    {
        var playField = CreateField(gruntCount);
        KillFamily(playField, 1);

        Assert.DoesNotContain(PickSentences(CreateGame(), playField), RobotTaunts.IsChickenCall);
    }

    [Theory]
    [InlineData(ManyRobots)]
    [InlineData(RobotTaunts.FewRobotsLeft)]
    public void WithOneRescuedAndTheOtherDead_NobodyIsAChicken(int gruntCount)
    {
        var playField = CreateField(gruntCount);
        playField.PlayfieldEntities.FamilyList[0].Rescue();
        playField.PlayfieldPlayers.GetState(playField.Player).CountRescuedFamilyMembers();
        KillFamily(playField, 1);

        Assert.DoesNotContain(PickSentences(CreateGame(), playField), RobotTaunts.IsChickenCall);
    }

    [Fact]
    public void ARescueOnAnEarlierLife_Counts()
    {
        var playField = CreateField(RobotTaunts.FewRobotsLeft);
        KillFamily(playField, FamilyCount);
        var gameSession = CreateGame();
        gameSession.GetCurrent().RecordFamilyOnField(FamilyCount + 1, 1);

        Assert.DoesNotContain(PickSentences(gameSession, playField), RobotTaunts.IsChickenCall);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnAFieldWithNoFamily_OnlyAFamilyLostOnAnEarlierLife_MakesAChicken(bool hadFamilyOnEarlierLife)
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(1, ManyRobots, EnableBerzerkSpeak: true)).WithSeed(1).Build();
        var gameSession = CreateGame();
        if (hadFamilyOnEarlierLife)
            gameSession.GetCurrent().RecordFamilyOnField(FamilyCount, 0);

        Assert.Equal(hadFamilyOnEarlierLife, PickSentences(gameSession, playField).Any(RobotTaunts.IsChickenCall));
    }

    private static PlayField CreateField(int gruntCount, int hulkCount = 0)
    {
        var waveParams = new WaveParams(1, gruntCount, MommyCount: FamilyCount, HulkCount: hulkCount, EnableBerzerkSpeak: true);
        return new PlayFieldBuilder().WithParameters(waveParams).WithSeed(1).Build();
    }

    private static GameSession CreateGame(GameMode gameMode = GameMode.OnePlayer)
    {
        return GameSession.CreateNewGame(gameMode, new FakeInputSource(), new FakeInputSource());
    }

    private static void KillFamily(PlayField playField, int count)
    {
        foreach (var familyMember in playField.PlayfieldEntities.FamilyList.Where(familyMember => familyMember.IsAlive()).Take(count).ToList())
            familyMember.Kill();
    }

    private static List<IReadOnlyList<BerzerkWord>> PickSentences(GameSession gameSession, PlayField playField)
    {
        RobotTaunts robotTaunts = new(new Random(1), () => false, () => false, (_, _, _) => { });
        return Enumerable.Range(0, Taunts).Select(_ => robotTaunts.GetRandomSentence(gameSession, playField)).ToList();
    }
}
