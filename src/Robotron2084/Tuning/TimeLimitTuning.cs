using Microsoft.Xna.Framework;

namespace Robotron2084.Tuning;

/// <summary>How the countdown of a wave with a time limit looks. Port only. The wave tables say which waves have one, and how long it is.</summary>
public static class TimeLimitTuning
{
    /// <summary>The first number of the countdown. Nothing is shown while there are more seconds left than this.</summary>
    public const int CountdownStartSeconds = 10;

    /// <summary>How many times bigger than the arcade's large font the countdown's digits are.</summary>
    public const int CountdownScale = 12;

    /// <summary>The colour of the countdown: dim, so everything that walks over it stands out.</summary>
    public static readonly Color CountdownColour = new(56, 56, 80);
}
