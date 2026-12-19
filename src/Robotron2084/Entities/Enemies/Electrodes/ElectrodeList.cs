using Microsoft.Xna.Framework;
using Robotron2084.Entities.Collections;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>The electrodes on the field.</summary>
public sealed class ElectrodeList : EntityList<Electrode>
{
    /// <summary>Says whether no electrode touches a box, so that something can be put there.</summary>
    /// <param name="bounds">The box to test, in port pixels.</param>
    /// <returns>True when the box is clear of every electrode.</returns>
    public bool IsClearOf(Rectangle bounds)
    {
        for (var index = 0; index < Count; index++)
        {
            if (this[index].GetBounds().Intersects(bounds))
                return false;
        }

        return true;
    }
}
