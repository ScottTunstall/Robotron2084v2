namespace Robotron2084.Entities.Enemies.Electrodes.Models;

/// <summary>Which type of electrode a wave has. The wave tables say, for each wave.</summary>
/// <remarks>
///     Port only: the arcade has only the ordinary type. To add another type that cannot be destroyed, add it here and give
///     it a row in <see cref="IndestructibleElectrodeTypes" />.
/// </remarks>
public enum ElectrodeType
{
    /// <summary>The arcade's electrode. A laser destroys it, and it kills a player who walks into it.</summary>
    Ordinary = 0,

    /// <summary>
    ///     A big square block that keeps changing colour. Nothing destroys it, and it does not hurt a player: it only stands in
    ///     the way.
    /// </summary>
    Block = 1
}
