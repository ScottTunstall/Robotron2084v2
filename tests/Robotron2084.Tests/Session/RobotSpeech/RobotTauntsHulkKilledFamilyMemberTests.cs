using Robotron2084.Audio.Models;
using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Session.RobotSpeech;
using Xunit;

using static Robotron2084.Audio.Models.BerzerkWord;

namespace Robotron2084.Tests.Session.RobotSpeech;

/// <summary>What the robots say when a hulk kills a family member: in EXTENDED only, about half the time, one of two sentences.</summary>
public sealed class RobotTauntsHulkKilledFamilyMemberTests
{
    /// <summary>How many deaths the tests of chance use: enough for the shares to settle.</summary>
    private const int Deaths = 2000;

    private readonly List<(BerzerkVoiceSetting VoiceSetting, SpeechPriority Priority, IReadOnlyList<BerzerkWord> Words)> _said = [];

    [Fact]
    public void InClassic_NothingIsEverSaid()
    {
        SayForEveryDeath(GameStyle.Classic);

        Assert.Empty(_said);
    }

    [Fact]
    public void InExtended_TheRobotsSpeakForAboutHalfTheDeaths()
    {
        SayForEveryDeath(GameStyle.Extended);

        Assert.InRange(_said.Count, Deaths * 45 / 100, Deaths * 55 / 100);
    }

    [Fact]
    public void TheyHaveGotTheHuman_OrGotIt_AboutAsOftenAsEachOther()
    {
        SayForEveryDeath(GameStyle.Extended);

        var gotTheHumanCount = _said.Count(said => said.Words.SequenceEqual([Got, The, Human]));
        var gotItCount = _said.Count(said => said.Words.SequenceEqual([Got, It]));
        Assert.Equal(_said.Count, gotTheHumanCount + gotItCount);
        Assert.InRange(gotTheHumanCount, _said.Count * 45 / 100, _said.Count * 55 / 100);
    }

    [Fact]
    public void TheSentenceWaitsItsTurn_InTheVoiceOfGotTheHumanoid()
    {
        SayForEveryDeath(GameStyle.Extended);

        Assert.All(_said, said => Assert.Equal(SpeechPriority.Normal, said.Priority));
        Assert.All(_said, said => Assert.Equal(new BerzerkVoiceSetting(3, 7), said.VoiceSetting));
    }

    private void SayForEveryDeath(GameStyle gameStyle)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        var gameSession = GameSession.CreateNewGame(GameMode.OnePlayer, new FakeInputSource(), gameSettings: gameSettings);
        RobotTaunts robotTaunts = new(new Random(1), () => false, () => false,
            (voiceSetting, speechPriority, words) => _said.Add((voiceSetting, speechPriority, words)));

        for (var death = 0; death < Deaths; death++)
            robotTaunts.SayHulkKilledFamilyMember(gameSession);
    }
}
