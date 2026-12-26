using Robotron2084.Events;
using Robotron2084.Events.Models;

namespace Robotron2084.Session.RobotSpeech;

/// <summary>Has the robots say "BONUS WAVE" the moment a bonus wave starts (<see cref="RobotTaunts.SayBonusWaveStarted" />). Port only.</summary>
/// <param name="gameSession">The game, whose robots speak.</param>
public sealed class BonusWaveStartedSpeechListener(GameSession gameSession) : IGameEventListener
{
    /// <summary>Speaks when the event is a bonus wave starting; any other event is left alone.</summary>
    /// <param name="gameEvent">What happened.</param>
    public void Handle(GameEvent gameEvent)
    {
        if (gameEvent.Kind != GameEventKind.BonusWaveStarted)
            return;

        gameSession.RobotTaunts.SayBonusWaveStarted();
    }
}
