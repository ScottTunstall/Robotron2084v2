using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield;

/// <summary>
///     Says whether a rescue denies another player the points: both players were going for the same family member, and one
///     got there first. Port only: the arcade has no simultaneous game.
/// </summary>
internal static class DeniedRescues
{
    /// <summary>Says whether a rescue that is about to be made denies any other player.</summary>
    /// <param name="familyMember">The family member, who has not been rescued yet.</param>
    /// <param name="rescuer">The player who is rescuing them.</param>
    /// <param name="playField">The playfield they are on.</param>
    /// <returns>True when the rescuer and another living player were both going for the family member.</returns>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked during play: a LINQ lambda would capture the arguments and make a delegate on every call.")]
    public static bool IsAnyoneDenied(FamilyMember familyMember, Player rescuer, PlayField playField)
    {
        // Asked first, because a rescuer the family member walked into was not going for them.
        if (!IsTouchedOnTheWay(rescuer, familyMember))
            return false;

        foreach (var player in playField.Players)
            if (player != rescuer && player.IsAlive() && IsGoingFor(player, familyMember, playField))
                return true;

        return false;
    }

    /// <summary>
    ///     Says whether a player is going for a family member: if the player kept moving the same way, their box would touch the
    ///     family member's within <see cref="DeniedRescueTuning.ReachTicks" />, and would not touch another family member's first.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="familyMember">The family member. They are taken to stand still, as all the family are.</param>
    /// <param name="playField">The playfield, whose wall and indestructible electrodes stop the player.</param>
    private static bool IsGoingFor(Player player, FamilyMember familyMember, PlayField playField)
    {
        if (player.MovingDirection is not { } direction)
            return false;

        return IsTouchedOnTheWay(player, familyMember) || IsReachedFirst(player, direction, familyMember, playField);
    }

    /// <summary>Says whether the player, moving the same way, soon touches the family member, and touches nobody else before them.</summary>
    /// <param name="player">The player.</param>
    /// <param name="direction">The way the player is moving.</param>
    /// <param name="familyMember">The family member.</param>
    /// <param name="playField">The playfield.</param>
    private static bool IsReachedFirst(Player player, Direction8 direction, FamilyMember familyMember, PlayField playField)
    {
        var move = direction.ToIntVector();
        var position = player.Position;
        var bounds = player.GetBounds();
        for (var tick = 0; tick < DeniedRescueTuning.ReachTicks; tick++)
        {
            position = Player.GetPositionAfterMove(position, move, playField);
            bounds.X = position.X;
            bounds.Y = position.Y;
            if (bounds.Intersects(familyMember.GetBounds()))
                return true;

            if (IsTouchingAnyone(bounds, playField.PlayfieldEntities.FamilyList))
                return false;
        }

        return false;
    }

    /// <summary>Says whether a player has run into a family member: they touch, and the player is moving and not moving away.</summary>
    /// <param name="player">The player.</param>
    /// <param name="familyMember">The family member.</param>
    private static bool IsTouchedOnTheWay(Player player, FamilyMember familyMember)
    {
        var playerBounds = player.GetBounds();
        var familyMemberBounds = familyMember.GetBounds();
        if (player.MovingDirection is not { } direction || !playerBounds.Intersects(familyMemberBounds))
            return false;

        // More than 0 when the middle of the family member is ahead of the middle of the player, less than 0 when it is behind.
        var way = familyMemberBounds.Center - playerBounds.Center;
        var step = direction.ToIntVector();
        return (step.X * way.X) + (step.Y * way.Y) >= 0;
    }

    /// <summary>Says whether a box touches any family member who can be rescued.</summary>
    /// <param name="bounds">The box.</param>
    /// <param name="familyList">The family on the playfield.</param>
    private static bool IsTouchingAnyone(Rectangle bounds, FamilyList familyList)
    {
        for (var index = 0; index < familyList.Count; index++)
            if (familyList[index].IsGraspable() && bounds.Intersects(familyList[index].GetBounds()))
                return true;

        return false;
    }
}
