using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Events.Models;
using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States.Gameplay;
using Robotron2084.Tests.Audio;
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>A game listens for a denied rescue on its playfield, and says "DENIED" over whatever a robot is saying (port only).</summary>
[Collection("SoundFacade")]
public sealed class PlayingStateDeniedRescueTests : IDisposable
{
    private readonly FakeSpeechVoice _generalVoice = new();
    private readonly FakeSpeechVoice _robotVoice = new() { TicksPerLine = 1000 };

    /// <summary>Gives each test its own speech service, listened to by fake voices.</summary>
    public PlayingStateDeniedRescueTests()
    {
        Speech.Initialise(_robotVoice, _generalVoice);
        Speech.AttractMuted = false;
    }

    /// <summary>Leaves the shared speech service as it was before each test.</summary>
    public void Dispose()
    {
        Speech.ResetForTesting();
    }

    [Fact]
    public void ADeniedRescueOnTheField_IsSpokenOf_WhileARobotIsSpeaking()
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = GameStyle.Extended;
        var gameSession = GameSession.CreateNewGame(GameMode.TwoPlayerSimultaneous, new FakeInputSource(), new FakeInputSource(),
            gameSettings: gameSettings);
        var playField = new PlayingState(TestGameStateParams.Create(), gameSession).GetPlayField();
        Speech.Say("ROBOT");
        Speech.Tick();

        playField.GameEvents.Raise(new GameEvent(GameEventKind.RescueDenied, IntVector2.Zero));
        Speech.Tick();

        Assert.True(_robotVoice.IsSpeaking());
        Assert.Equal(["DENIED"], _generalVoice.SpokenLineNames);
    }
}
