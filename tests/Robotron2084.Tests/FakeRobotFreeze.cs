using Robotron2084.Entities.Collisions;
using Robotron2084.Level.Collisions;

namespace Robotron2084.Tests;

/// <summary>Says the robots are, or are not, held still, as the test chooses.</summary>
/// <param name="isFrozen">True to hold the robots still.</param>
internal sealed class FakeRobotFreeze(bool isFrozen) : IRobotFreeze
{
    /// <inheritdoc />
    public bool RobotsFrozen()
    {
        return isFrozen;
    }
}
