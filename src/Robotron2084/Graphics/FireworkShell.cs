using Robotron2084.Graphics.Models;

namespace Robotron2084.Graphics;

/// <summary>
///     A firework in flight, before it bursts: it flies on an arc, slowed by gravity on the way up, and bursts at the top of
///     the arc. Its position and speeds are whole numbers of 256ths of an arcade pixel. Port only.
/// </summary>
internal sealed class FireworkShell
{
    /// <summary>Makes a shell where it is fired from, flying upwards.</summary>
    /// <param name="x">Where it starts, across, in 256ths of an arcade pixel.</param>
    /// <param name="y">Where it starts, down, in 256ths of an arcade pixel.</param>
    /// <param name="velocityX">How fast it moves across, in 256ths of an arcade pixel a tick: below 0 is to the left.</param>
    /// <param name="velocityY">How fast it moves down, in 256ths of an arcade pixel a tick: below 0, as it starts, is upwards.</param>
    /// <param name="gravity">How much faster it falls each tick, in 256ths of an arcade pixel a tick.</param>
    /// <param name="burstRow">The size of burst it makes.</param>
    /// <param name="colourIndex">Which of the display's colours it and its sparks are drawn in.</param>
    public FireworkShell(int x, int y, int velocityX, int velocityY, int gravity, FireworkBurstRow burstRow, int colourIndex)
    {
        X = x;
        Y = y;
        VelocityX = velocityX;
        VelocityY = velocityY;
        Gravity = gravity;
        BurstRow = burstRow;
        ColourIndex = colourIndex;
    }

    /// <summary>The size of burst it makes.</summary>
    public FireworkBurstRow BurstRow { get; }

    /// <summary>Which of the display's colours it and its sparks are drawn in.</summary>
    public int ColourIndex { get; }

    /// <summary>How fast it moves across, in 256ths of an arcade pixel a tick: below 0 is to the left.</summary>
    public int VelocityX { get; }

    /// <summary>How fast it moves down, in 256ths of an arcade pixel a tick: below 0 is upwards.</summary>
    public int VelocityY { get; private set; }

    /// <summary>Where it is across, in 256ths of an arcade pixel.</summary>
    public int X { get; private set; }

    /// <summary>Where it is down, in 256ths of an arcade pixel.</summary>
    public int Y { get; private set; }

    /// <summary>How much faster it falls each tick, in 256ths of an arcade pixel a tick.</summary>
    private int Gravity { get; }

    /// <summary>Says whether it has reached the top of its arc, where it bursts: it has stopped rising.</summary>
    public bool HasReachedBurstPoint()
    {
        return VelocityY >= 0;
    }

    /// <summary>Moves it along its arc by one port tick.</summary>
    public void Update()
    {
        X += VelocityX;
        Y += VelocityY;
        VelocityY += Gravity;
    }
}
