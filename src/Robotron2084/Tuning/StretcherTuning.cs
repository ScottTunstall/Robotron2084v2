namespace Robotron2084.Tuning;

/// <summary>How the stretcher that carries off a dead player animates and walks. The stretcher is port only, so none of this comes from the arcade.</summary>
public static class StretcherTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each of the
    ///     stretcher's two walk frames shows for.
    /// </summary>
    public const int AnimationIntervalArcadeFrames = 8;

    /// <summary>
    ///     How far the stretcher walks to the right in a second, in port pixels: three quarters of the player's own speed.
    ///     It moves on by whole pixels each <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>, carrying
    ///     what is left over to the next.
    /// </summary>
    public const int PixelsPerSecond = PlayerTuning.PlayerSpeedX * Robotron2084.Core.ArcadeClock.PortTicksPerSecond * 3 / 4;
}
