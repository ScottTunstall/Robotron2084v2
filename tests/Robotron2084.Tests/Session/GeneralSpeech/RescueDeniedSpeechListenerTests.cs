using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Events.Models;
using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.GeneralSpeech;
using Robotron2084.Session.Models;
using Robotron2084.Tests.Audio;
using Xunit;

namespace Robotron2084.Tests.Session.GeneralSpeech;

/// <summary>"DENIED" is said when a rescue denies a player, in the EXTENDED game only.</summary>
[Collection("SoundFacade")]
public sealed class RescueDeniedSpeechListenerTests : IDisposable
{
    private readonly FakeSpeechVoice _generalVoice = new();
    private readonly FakeSpeechVoice _robotVoice = new();

    /// <summary>Gives each test its own speech service, listened to by fake voices.</summary>
    public RescueDeniedSpeechListenerTests()
    {
        Speech.Initialise(_robotVoice, _generalVoice);
        Speech.AttractMuted = false;
    }

    /// <summary>Leaves the shared speech service as it was before each test.</summary>
    public void Dispose()
    {
        Speech.ResetForTesting();
    }

    [Theory]
    [InlineData(GameStyle.Extended, GameEventKind.RescueDenied, true)]
    [InlineData(GameStyle.Extended, GameEventKind.FamilyMemberRescued, false)]
    [InlineData(GameStyle.Classic, GameEventKind.RescueDenied, false)]
    public void OnlyADeniedRescueInAnExtendedGameIsSpokenOf(GameStyle gameStyle, GameEventKind gameEventKind, bool isSpokenOf)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        var gameSession = GameSession.CreateNewGame(GameMode.TwoPlayerSimultaneous, new FakeInputSource(), gameSettings: gameSettings);

        new RescueDeniedSpeechListener(gameSession).Handle(new GameEvent(gameEventKind, IntVector2.Zero));
        Speech.Tick();

        Assert.Equal(isSpokenOf ? ["DENIED"] : [], _generalVoice.SpokenLineNames);
        Assert.Empty(_robotVoice.SpokenLineNames);
    }
}
