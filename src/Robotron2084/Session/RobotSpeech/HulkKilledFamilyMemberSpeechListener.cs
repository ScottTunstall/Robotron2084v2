using Robotron2084.Events;
using Robotron2084.Events.Models;

namespace Robotron2084.Session.RobotSpeech;

/// <summary>
///     Has the robots say, some of the time, that they have got a family member the moment a hulk kills one
///     (<see cref="RobotTaunts.SayHulkKilledFamilyMember" />). Port only.
/// </summary>
/// <param name="gameSession">The game, whose robots speak.</param>
public sealed class HulkKilledFamilyMemberSpeechListener(GameSession gameSession) : IGameEventListener
{
    /// <summary>Lets the robots speak when the event is a hulk killing a family member; any other event is left alone.</summary>
    /// <param name="gameEvent">What happened.</param>
    public void Handle(GameEvent gameEvent)
    {
        if (gameEvent.Kind != GameEventKind.HulkKilledFamilyMember)
            return;

        gameSession.RobotTaunts.SayHulkKilledFamilyMember(gameSession);
    }
}
