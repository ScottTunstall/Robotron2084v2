using Robotron2084.Core;
using Robotron2084.Core.Models;

namespace Robotron2084.Entities.Players;

/// <summary>Says when the player's next laser is due while the fire control is held.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Disassembly: <c>READ_PLAYER_FIRE_JOYSTICK</c> (<c>$31C1</c>), which runs once a frame. It counts the frames the
///             fire stick has been held one way, and starts the count again when the way changes (<c>$31CD</c> to
///             <c>$31D3</c>). Pressing it is a change too.
///         </item>
///         <item>A laser is due on the second frame (<c>$31D9</c>), and on every eighth (<c>$31DD</c>).</item>
///         <item>
///             When the most lasers are already in flight, the count goes back by one (<c>$322D</c>), so the shot is tried
///             again on the next frame.
///         </item>
///     </list>
/// </remarks>
internal sealed class LaserFireTimer
{
    /// <summary>How many arcade frames pass between one laser and the next while the control is held one way.</summary>
    private const int FireIntervalArcadeFrames = 8;

    /// <summary>How many arcade frames after the control is pressed, or turned, the player fires that way.</summary>
    private const int NewDirectionWaitArcadeFrames = 2;

    private readonly ArcadeFrameTimer _arcadeFrameTimer = new();

    /// <summary>The way the control is held, or null when it is not held.</summary>
    private Direction8? _direction;

    /// <summary>How many arcade frames the control has been held this way.</summary>
    private int _heldArcadeFrames;

    /// <summary>Counts one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>, and says whether a laser is due on it.</summary>
    /// <param name="direction">The way the player is firing, or null when the fire control is not held.</param>
    /// <returns>True when a laser is due. If it cannot be fired, call <see cref="TryAgainOnNextArcadeFrame" />.</returns>
    public bool Tick(Direction8? direction)
    {
        if (!_arcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            return false;

        if (direction != _direction)
        {
            _direction = direction;
            _heldArcadeFrames = 0;
            return false;
        }

        if (direction is null)
            return false;

        _heldArcadeFrames++;
        return _heldArcadeFrames == NewDirectionWaitArcadeFrames || _heldArcadeFrames % FireIntervalArcadeFrames == 0;
    }

    /// <summary>Makes the laser that was due, and could not be fired, due again on the next arcade frame.</summary>
    public void TryAgainOnNextArcadeFrame()
    {
        _heldArcadeFrames--;
    }

    /// <summary>Forgets that the control was held, so that holding it counts as a new press.</summary>
    public void Restart()
    {
        _direction = null;
    }
}
