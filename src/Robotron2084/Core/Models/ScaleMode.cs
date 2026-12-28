namespace Robotron2084.Core.Models;

/// <summary>How the canvas is fitted into the window.</summary>
public enum ScaleMode
{
    /// <summary>The largest whole multiple of the canvas that fits, and never less than one: crisp, but it leaves bars and crops a small window.</summary>
    Integer,

    /// <summary>The exact uniform fraction, so the canvas fills as much of the window as its shape allows.</summary>
    Fill,

    /// <summary>As <see cref="Fill" />, but bigger where there is room at the sides: the empty rows at the top and bottom may be cut off.</summary>
    FillTrimmed
}
