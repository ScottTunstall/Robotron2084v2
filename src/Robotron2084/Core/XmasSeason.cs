namespace Robotron2084.Core;

/// <summary>Says when it is the time of year for the game's Christmas extras. Port only (notes §168, §169).</summary>
public static class XmasSeason
{
    /// <summary>The month the Christmas extras are out in: December.</summary>
    private const int December = 12;

    /// <summary>Says whether it is December, where the player is.</summary>
    /// <param name="timeProvider">The clock and the time zone to go by.</param>
    public static bool IsNow(TimeProvider timeProvider)
    {
        return timeProvider.GetLocalNow().Month == December;
    }
}
