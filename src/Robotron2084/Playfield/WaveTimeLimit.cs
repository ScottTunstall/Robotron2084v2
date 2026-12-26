using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Events.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield;

/// <summary>
///     The time limit of a wave that has one, such as a bonus room. It counts the time down, shows the last seconds behind
///     everything on the playfield, and says when the time is up. Port only.
/// </summary>
/// <remarks>
///     Raises <see cref="GameEventKind.TimeLimitSecondStarted" /> on the playfield at the start of every second, with how
///     many seconds are left.
/// </remarks>
internal sealed class WaveTimeLimit
{
    private readonly PlayField _playField;
    private int? _lastSecondsLeftRaised;
    private int _ticksLeft;

    /// <summary>Makes the limit with all its time left.</summary>
    /// <param name="playField">The playfield, whose wave says how long it lasts.</param>
    public WaveTimeLimit(PlayField playField)
    {
        _playField = playField;
        _ticksLeft = playField.WaveParams.TimeLimitInSeconds * ArcadeClock.PortTicksPerSecond;
    }

    /// <summary>How many seconds are left, counting one that has begun as a whole one. It is 0 only when the time is up.</summary>
    public int SecondsLeft => (_ticksLeft + ArcadeClock.PortTicksPerSecond - 1) / ArcadeClock.PortTicksPerSecond;

    /// <summary>Counts one <see cref="ArcadeClock.PortTicksPerSecond">tick</see> of the time. The playfield calls it only once the game is live.</summary>
    public void Update()
    {
        if (_ticksLeft == 0)
            return;

        if (_lastSecondsLeftRaised != SecondsLeft)
        {
            _lastSecondsLeftRaised = SecondsLeft;
            _playField.GameEvents.Raise(new GameEvent(GameEventKind.TimeLimitSecondStarted, IntVector2.Zero, SecondsLeft: SecondsLeft));
        }

        _ticksLeft--;
    }

    /// <summary>
    ///     Draws the seconds left, big and dim in the middle of the playfield, once the countdown has begun. Everything else is
    ///     drawn over it.
    /// </summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!IsCountdownShown())
            return;

        _playField.TextureSet.ArcadeText.DrawBackgroundNumber(spriteBatch, SecondsLeft, _playField.GetPlayfieldBounds());
    }

    /// <summary>Says whether the seconds left are few enough to be shown.</summary>
    internal bool IsCountdownShown()
    {
        return SecondsLeft <= TimeLimitTuning.CountdownStartSeconds;
    }

    /// <summary>Says whether the time is up.</summary>
    public bool IsTimeUp()
    {
        return _ticksLeft == 0;
    }
}
