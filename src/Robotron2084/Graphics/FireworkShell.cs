using Robotron2084.Graphics.Models;

namespace Robotron2084.Graphics;

/// <summary>
///     A firework on its way up, before it bursts. Its position and speed are whole numbers of 256ths of an arcade pixel.
///     Port only.
/// </summary>
internal sealed class FireworkShell
{
    /// <summary>Makes a shell at the bottom of the screen, rising.</summary>
    /// <param name="x">Where it rises, across, in 256ths of an arcade pixel.</param>
    /// <param name="y">Where it starts, down, in 256ths of an arcade pixel.</param>
    /// <param name="riseSpeed">How fast it rises, in 256ths of an arcade pixel a tick.</param>
    /// <param name="burstY">How high it bursts, down from the top, in 256ths of an arcade pixel.</param>
    /// <param name="burstRow">The size of burst it makes.</param>
    /// <param name="colourIndex">Which of the display's colours it and its sparks are drawn in.</param>
    public FireworkShell(int x, int y, int riseSpeed, int burstY, FireworkBurstRow burstRow, int colourIndex)
    {
        X = x;
        Y = y;
        RiseSpeed = riseSpeed;
        BurstY = burstY;
        BurstRow = burstRow;
        ColourIndex = colourIndex;
    }

    /// <summary>The size of burst it makes.</summary>
    public FireworkBurstRow BurstRow { get; }

    /// <summary>How high it bursts, down from the top, in 256ths of an arcade pixel.</summary>
    public int BurstY { get; }

    /// <summary>Which of the display's colours it and its sparks are drawn in.</summary>
    public int ColourIndex { get; }

    /// <summary>How fast it rises, in 256ths of an arcade pixel a tick.</summary>
    public int RiseSpeed { get; }

    /// <summary>Where it is across, in 256ths of an arcade pixel.</summary>
    public int X { get; }

    /// <summary>Where it is down, in 256ths of an arcade pixel.</summary>
    public int Y { get; private set; }

    /// <summary>Says whether it has risen as high as it bursts.</summary>
    public bool HasReachedBurstHeight()
    {
        return Y <= BurstY;
    }

    /// <summary>Moves it up by one port tick.</summary>
    public void Update()
    {
        Y -= RiseSpeed;
    }
}
