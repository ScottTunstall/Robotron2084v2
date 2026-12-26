using Robotron2084.Events;
using Robotron2084.Events.Models;

namespace Robotron2084.Session.RobotSpeech;

/// <summary>Has the robots count down the last seconds of a wave's time limit (<see cref="RobotTaunts.SaySecondsLeft" />). Port only.</summary>
/// <param name="gameSession">The game, whose robots speak.</param>
public sealed class TimeLimitCountdownSpeechListener(GameSession gameSession) : IGameEventListener
{
    /// <summary>Speaks when the event is a new second of the time limit; any other event is left alone.</summary>
    /// <param name="gameEvent">What happened.</param>
    public void Handle(GameEvent gameEvent)
    {
        if (gameEvent is { Kind: GameEventKind.TimeLimitSecondStarted, SecondsLeft: { } secondsLeft })
            gameSession.RobotTaunts.SaySecondsLeft(secondsLeft);
    }
}
