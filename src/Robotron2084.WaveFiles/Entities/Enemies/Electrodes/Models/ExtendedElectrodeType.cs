namespace Robotron2084.Entities.Enemies.Electrodes.Models;

/// <summary>Which type of electrode an EXTENDED wave has: one of the arcade's nine shapes, or a type of the port's own.</summary>
/// <remarks>
///     A laser destroys any of the nine shapes, and they kill a player who walks into one. Their numbers are their places in the arcade's own list.
///     <list type="bullet">
///         <item>Original source: <c>RRP8.ASM</c>, the images from <c>PSTP1V</c> on. It names only the first four shapes.</item>
///         <item>Disassembly: the entries from <c>$3B05</c> to <c>$3B85</c>, in the same order as here.</item>
///     </list>
///     To add another type that cannot be destroyed, add it here and give it a row in <c>IndestructibleElectrodeTypes</c>. It has nothing to do with
///     CLASSIC's list (<see cref="ClassicElectrodeType" />), though some of the names are the same: never convert one to the other.
/// </remarks>
public enum ExtendedElectrodeType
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
    Spiral = 8,

    /// <summary>
    ///     A big square block that keeps changing colour (port only). Nothing destroys it, and it does not hurt a player: it only
    ///     stands in the way.
    /// </summary>
    Block = 9
}
