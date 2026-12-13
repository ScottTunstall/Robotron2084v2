using Robotron2084.Entities;
using Robotron2084.Level.Models;

namespace Robotron2084.Level.Collisions.Models;

/// <summary>An enemy (a robot or an electrode) touched a player who is protected after a death.</summary>
/// <param name="Enemy">The enemy.</param>
/// <param name="EnemyKindRow">The registry row of its kind, which says how it dies.</param>
/// <param name="Player">The protected player.</param>
internal sealed record EnemyTouchedInvinciblePlayerResult(IEntity Enemy, EnemyKindRow EnemyKindRow, Player Player) : CollisionResult;
