using Robotron2084.Core;

namespace Robotron2084.Tuning;

/// <summary>When a player counts as going for a family member that another player rescues. Port only.</summary>
public static class DeniedRescueTuning
{
    /// <summary>
    ///     How soon a player who kept moving the same way would have to touch a family member to be going for them: a second, in
    ///     <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.
    /// </summary>
    public const int ReachTicks = ArcadeClock.PortTicksPerSecond;
}
