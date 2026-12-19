using Robotron2084.Audio;
using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.States.ScoreEntry;
using Robotron2084.Tests.Audio;
using Robotron2084.Tests.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.ScoreEntry;

/// <summary>The initials page opens to the crowd roar when the score beats the top score, in both game styles.</summary>
[Collection("SoundFacade")]
public sealed class InitialsEntryStateSoundTests : IDisposable
{
    /// <summary>The sound board's number for the crowd roar, CDR.</summary>
    private const int CrowdRoarSoundNumber = 0x3A;

    private readonly RecordingSink _recordingSink = new();
    private readonly bool _wasAttractMuted = Sound.AttractMuted;
    private readonly bool _wasEnabled = Sound.Enabled;

    /// <summary>Listens to the shared sound service with a recording sink.</summary>
    public InitialsEntryStateSoundTests()
    {
        Sound.AttractMuted = false;
        Sound.Enabled = true;
        Sound.Initialise(_recordingSink);
    }

    /// <summary>Leaves the shared sound service as it was before each test.</summary>
    public void Dispose()
    {
        Sound.Enabled = _wasEnabled;
        Sound.AttractMuted = _wasAttractMuted;
    }

    [Theory]
    [InlineData(GameStyle.Classic)]
    [InlineData(GameStyle.Extended)]
    public void AScoreThatBeatsTheTopScore_OpensToTheCrowdRoar(GameStyle gameStyle)
    {
        OpenPage(gameStyle, HighScoreTable.FactoryTopScoreEntry.Score + 1);

        Assert.Contains(CrowdRoarSoundNumber, GetSoundsPlayed());
    }

    [Theory]
    [InlineData(GameStyle.Classic)]
    [InlineData(GameStyle.Extended)]
    public void AScoreBelowTheTopScore_OpensQuietly(GameStyle gameStyle)
    {
        OpenPage(gameStyle, HighScoreTable.FactoryTopScoreEntry.Score);

        Assert.Empty(GetSoundsPlayed());
    }

    private static void OpenPage(GameStyle gameStyle, int points)
    {
        var gameStateParams = HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(), gameStyle);
        var score = new FinalScore(1, points);
        _ = new InitialsEntryState(gameStateParams, new ScoreEntryCeremony(gameStateParams, [score]), score);
    }

    private List<int> GetSoundsPlayed()
    {
        for (var tick = 0; tick < 5; tick++)
            Sound.Tick();

        return _recordingSink.SoundNumbers();
    }
}
