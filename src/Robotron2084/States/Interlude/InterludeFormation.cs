using Robotron2084.Core;
using Robotron2084.Playfield;

namespace Robotron2084.States.Interlude;

/// <summary>Where the interlude's figures stand at the start of each of its two phases.</summary>
internal static class InterludeFormation
{
    private const int GroupSpacing = 24;
    private const int ChaseGap = 48;
    private const int BrainQueueGap = 8;

    /// <summary>The brains wait off the left edge, with the players queued behind them.</summary>
    public static void ArrangeForChase(IReadOnlyList<InterludeSprite> brains, IReadOnlyList<InterludeSprite> players)
    {
        for (var index = 0; index < brains.Count; index++)
            PlaceOnRow(brains[index], -brains[index].Bounds.Width - (index * GetBrainSpacing(brains)));

        PlacePlayers(players, GetChasingPlayerX(brains, players));
    }

    /// <summary>
    ///     The family waits off the right edge with the brains queued behind; the players wait off the left edge.
    /// </summary>
    public static void ArrangeForFlight(IReadOnlyList<InterludeSprite> family,
        IReadOnlyList<InterludeSprite> brains, IReadOnlyList<InterludeSprite> players)
    {
        for (var index = 0; index < family.Count; index++)
            PlaceOnRow(family[index], ScreenSize.Width + (index * GroupSpacing));

        var firstBrainX = family.Max(sprite => sprite.Bounds.Right) + ChaseGap;
        for (var index = 0; index < brains.Count; index++)
            PlaceOnRow(brains[index], firstBrainX + (index * GetBrainSpacing(brains)));

        PlacePlayers(players, -players[0].Bounds.Width - ChaseGap);
    }

    /// <summary>How far the chase formation must travel for all of it to leave the right edge.</summary>
    public static int GetChaseDistance(IReadOnlyList<InterludeSprite> brains, IReadOnlyList<InterludeSprite> players)
    {
        return ScreenSize.Width - GetChasingPlayerX(brains, players);
    }

    private static int GetBrainSpacing(IReadOnlyList<InterludeSprite> brains)
    {
        return brains[0].Bounds.Width + BrainQueueGap;
    }

    private static int GetChasingPlayerX(IReadOnlyList<InterludeSprite> brains,
        IReadOnlyList<InterludeSprite> players)
    {
        var trailingBrainX = -brains[0].Bounds.Width - ((brains.Count - 1) * GetBrainSpacing(brains));
        return trailingBrainX - ChaseGap - players[0].Bounds.Width;
    }

    private static void PlaceOnRow(InterludeSprite sprite, int x, int yOffset = 0)
    {
        var field = PlayfieldLayout.GetInnerBounds();
        var rowY = field.Top + (field.Height / 2);
        sprite.MoveTo(x, rowY - sprite.Bounds.Height + yOffset);
    }

    private static void PlacePlayers(IReadOnlyList<InterludeSprite> players, int x)
    {
        // Two players straddle the row, one above and one below it.
        for (var index = 0; index < players.Count; index++)
            PlaceOnRow(players[index], x, ((index * 2) - (players.Count - 1)) * GroupSpacing);
    }
}
