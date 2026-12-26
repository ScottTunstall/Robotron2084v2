using Microsoft.Xna.Framework;
using Robotron2084.Entities.Collections;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>The electrodes on the playfield that nothing can destroy, in the order they were put on. Port only.</summary>
public sealed class IndestructibleElectrodeList : EntityList<IndestructibleElectrode>
{
    /// <summary>Says whether one of the electrodes stops something from moving.</summary>
    /// <param name="from">The mover's box before the move, in port pixels.</param>
    /// <param name="to">Its box after the move.</param>
    /// <remarks>An electrode the mover is already touching does not stop it, so nothing can be stuck inside one.</remarks>
    public bool IsInTheWay(Rectangle from, Rectangle to)
    {
        for (var index = 0; index < Count; index++)
        {
            var electrodeBounds = this[index].GetBounds();
            if (electrodeBounds.Intersects(to) && !electrodeBounds.Intersects(from))
                return true;
        }

        return false;
    }
}
