namespace Robotron2084.Entities.Enemies.Electrodes.Models;

/// <summary>Which electrode a CLASSIC wave has: one of the nine shapes in the arcade game, and nothing else.</summary>
/// <remarks>
///     Nothing may be added to it. It has nothing to do with EXTENDED's list (<see cref="ExtendedElectrodeType" />),
///     though some of the names are the same: never convert one to the other. Each number is the shape's place in the arcade's own list.
///     <list type="bullet">
///         <item>Original source: <c>RRP8.ASM</c>, the images from <c>PSTP1V</c> on. It names only the first four shapes.</item>
///         <item>Disassembly: the entries from <c>$3B05</c> to <c>$3B85</c>, in the same order as here.</item>
///     </list>
/// </remarks>
public enum ClassicElectrodeType
{    /// <summary>A star: a dot with eight rays.</summary>
    Star = 0,

    /// <summary>A snowflake: a diamond of small dots.</summary>
    Snowflake = 1,

    /// <summary>A solid square.</summary>
    Square = 2,

    /// <summary>A triangle that rises to the right.</summary>
    Triangle = 3,

    /// <summary>An upright rectangle. It is thinner than the others.</summary>
    Rectangle = 4,

    /// <summary>A solid diamond.</summary>
    Diamond = 5,

    /// <summary>The number 2084 in a box. It is wider and shorter than the others.</summary>
    TwentyEightyFour = 6,

    /// <summary>A square with a hole in the middle and a point on each side.</summary>
    HollowSquare = 7,

    /// <summary>A square spiral.</summary>
    Spiral = 8
}
