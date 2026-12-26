using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Tests.Entities.Extensions;
using Robotron2084.Playfield;

namespace Robotron2084.Tests;

/// <summary>Has player 1's lasers hit things, for a test of something that takes more than one hit.</summary>
internal static class LaserHits
{
    /// <summary>Hits an enemy with one of player 1's lasers.</summary>
    /// <param name="playField">The playfield, which must be live.</param>
    /// <param name="target">The enemy.</param>
    /// <param name="enemyKind">Its kind.</param>
    public static void Hit(PlayField playField, IEntity target, EnemyKind enemyKind)
    {
        var laser = playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.FireAndGet(target.Position, Direction8.Right);
        new CollisionResponder(playField).Respond(new LaserHitResult(laser, target, EnemyKinds.GetInfo(enemyKind)));
    }
}
