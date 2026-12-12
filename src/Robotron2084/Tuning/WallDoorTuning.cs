namespace Robotron2084.Tuning;

/// <summary>
///     How the doors in the playfield's walls open and shut. When they open and what comes through is <see cref="DoorwayTuning" />. Port
///     only: the arcade has none.
/// </summary>
public static class WallDoorTuning
{
    /// <summary>How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> a door takes to slide shut.</summary>
    public const int CloseTicks = 30;

    /// <summary>How far in from each end of a wall a door's opening is kept, in arcade pixels, so it is never in a corner.</summary>
    public const int CornerMarginArcadePixels = 16;

    /// <summary>How wide a door's opening is, in arcade pixels. It is the length of wall the two panels cover when shut.</summary>
    public const int GapArcadePixels = 40;

    /// <summary>How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> a door takes to slide open.</summary>
    public const int OpenTicks = 30;

    /// <summary>
    ///     How close to a wall, in arcade pixels, a living player stops a door opening in it. The robots would come through on
    ///     top of the player, so the player is given a chance: the door opens in another wall, or waits.
    /// </summary>
    public const int PlayerClearanceArcadePixels = 48;
}
