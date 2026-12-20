using Robotron2084.Events;
using Robotron2084.Events.Models;

namespace Robotron2084.Session.RobotSpeech;

/// <summary>Has the robots say "INTRUDER ALERT INTRUDER ALERT" the moment the EvilOttos arrive (<see cref="RobotTaunts.SayEvilOttosArrived" />). Port only.</summary>
/// <param name="gameSession">The game, whose robots speak.</param>
public sealed class EvilOttosArrivedSpeechListener(GameSession gameSession) : IGameEventListener
{
    /// <summary>Speaks when the event is the EvilOttos arriving; any other event is left alone.</summary>
    /// <param name="gameEvent">What happened.</param>
    public void Handle(GameEvent gameEvent)
    {
        if (gameEvent.Kind != GameEventKind.EvilOttosArrived)
            return;

        gameSession.RobotTaunts.SayEvilOttosArrived();
    }
}
