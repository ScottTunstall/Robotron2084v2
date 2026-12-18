namespace Robotron2084.Graphics;

/// <summary>
///     One spark thrown out by a firework burst. Its position and speed are whole numbers of 256ths of an arcade pixel, so
///     it moves with integer arithmetic only. Port only.
/// </summary>
internal sealed class FireworkSpark
{
    /// <summary>Makes a spark at the middle of a burst, flying out.</summary>
    /// <param name="x">Where it starts across, in 256ths of an arcade pixel.</param>
    /// <param name="y">Where it starts down, in 256ths of an arcade pixel.</param>
    /// <param name="velocityX">How fast it moves across, in 256ths of an arcade pixel a tick.</param>
    /// <param name="velocityY">How fast it moves down, in 256ths of an arcade pixel a tick.</param>
    /// <param name="lifeTicks">How many port ticks it lasts.</param>
    /// <param name="colourIndex">Which of the display's colours it starts on.</param>
    /// <param name="flickerPhase">0 or 1: which ticks it shows on while it flickers out, so neighbouring sparks take turns.</param>
    public FireworkSpark(int x, int y, int velocityX, int velocityY, int lifeTicks, int colourIndex, int flickerPhase)
    {
        X = x;
        Y = y;
        VelocityX = velocityX;
        VelocityY = velocityY;
        LifeTicks = lifeTicks;
        TicksLeft = lifeTicks;
        ColourIndex = colourIndex;
        FlickerPhase = flickerPhase;
    }

    /// <summary>Which of the display's colours it starts on.</summary>
    public int ColourIndex { get; }

    /// <summary>0 or 1: which ticks it shows on while it flickers out.</summary>
    public int FlickerPhase { get; }

    /// <summary>How many port ticks it lasts in all.</summary>
    public int LifeTicks { get; }

    /// <summary>How many port ticks it has left.</summary>
    public int TicksLeft { get; private set; }

    /// <summary>How fast it moves across, in 256ths of an arcade pixel a tick.</summary>
    public int VelocityX { get; private set; }

    /// <summary>How fast it moves down, in 256ths of an arcade pixel a tick.</summary>
    public int VelocityY { get; private set; }

    /// <summary>Where it is across, in 256ths of an arcade pixel.</summary>
    public int X { get; private set; }

    /// <summary>Where it is down, in 256ths of an arcade pixel.</summary>
    public int Y { get; private set; }

    /// <summary>How many port ticks it has been alive.</summary>
    public int GetAgeTicks()
    {
        return LifeTicks - TicksLeft;
    }

    /// <summary>Says whether it still has ticks left.</summary>
    public bool IsAlive()
    {
        return TicksLeft > 0;
    }

    /// <summary>
    ///     Moves it on by one port tick: it moves by its speed, the air slows it by a fraction, gravity pulls it down, and it
    ///     loses a tick of life.
    /// </summary>
    /// <param name="gravity">How much faster it falls each tick, in 256ths of an arcade pixel a tick.</param>
    /// <param name="dragShift">How much the air slows it each tick, as a shift: 5 takes away a 32nd of its speed.</param>
    public void Update(int gravity, int dragShift)
    {
        X += VelocityX;
        Y += VelocityY;
        VelocityX -= VelocityX >> dragShift;
        VelocityY -= VelocityY >> dragShift;
        VelocityY += gravity;
        TicksLeft--;
    }
}
