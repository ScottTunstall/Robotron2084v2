using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Session.RobotSpeech;
using Robotron2084.Tests.Audio;
using Xunit;

namespace Robotron2084.Tests.Session.RobotSpeech;

/// <summary>The robots may speak when a hulk kills a family member, and not when anything else does.</summary>
[Collection("SoundFacade")]
public sealed class HulkKilledFamilyMemberSpeechListenerTests : IDisposable
{
    /// <summary>More deaths than the robots could let pass in silence, at one spoken line in two.</summary>
    private const int DeathsSureToBeSpokenOf = 100;

    private readonly FakeSpeechVoice _voice = new() { TicksPerLine = 1 };

    /// <summary>Gives each test its own speech service, listened to by a fake voice.</summary>
    public HulkKilledFamilyMemberSpeechListenerTests()
    {
        Speech.Initialise(_voice);
        Speech.AttractMuted = false;
    }

    /// <summary>Leaves the shared speech service as it was before each test.</summary>
    public void Dispose()
    {
        Speech.ResetForTesting();
    }

    [Theory]
    [InlineData(GameEventKind.HulkKilledFamilyMember, true)]
    [InlineData(GameEventKind.FamilyMemberKilled, false)]
    [InlineData(GameEventKind.FamilyMemberRescued, false)]
    public void OnlyAHulksKillIsSpokenOf(GameEventKind gameEventKind, bool isSpokenOf)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = GameStyle.Extended;
        var gameSession = GameSession.CreateNewGame(GameMode.OnePlayer, new FakeInputSource(), gameSettings: gameSettings);
        var hulkKilledFamilyMemberSpeechListener = new HulkKilledFamilyMemberSpeechListener(gameSession);

        for (var death = 0; death < DeathsSureToBeSpokenOf; death++)
            hulkKilledFamilyMemberSpeechListener.Handle(new GameEvent(gameEventKind, IntVector2.Zero));

        Assert.Equal(isSpokenOf, Speech.IsBusy());
    }
}
