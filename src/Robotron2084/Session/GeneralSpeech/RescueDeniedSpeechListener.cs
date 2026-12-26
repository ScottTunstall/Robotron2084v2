using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Session.Models;

namespace Robotron2084.Session.GeneralSpeech;

/// <summary>In an EXTENDED game, says "DENIED" the moment a player rescues a family member another player was going for. Port only.</summary>
/// <param name="gameSession">The game, which says which game style it is.</param>
public sealed class RescueDeniedSpeechListener(GameSession gameSession) : IGameEventListener
{
    /// <summary>Speaks when the event is a rescue being denied; any other event is left alone.</summary>
    /// <param name="gameEvent">What happened.</param>
    public void Handle(GameEvent gameEvent)
    {
        if (gameEvent.Kind != GameEventKind.RescueDenied || gameSession.GameSettings.GameStyle != GameStyle.Extended)
            return;

        Speech.SayGeneral(GeneralLine.Denied);
    }
}
