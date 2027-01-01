using Robotron2084.Entities.Players;
using Robotron2084.Playfield.Models;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>A player laser hit an enemy.</summary>
/// <param name="PlayerLaser">The laser that hit.</param>
/// <param name="TargetEntity">The enemy it hit.</param>
/// <param name="EnemyKindRow">The registry row of the enemy's kind, which says what a hit does.</param>
internal sealed record LaserHitResult(PlayerLaser PlayerLaser, IEntity TargetEntity, EnemyKindRow EnemyKindRow) : ICollisionResult;
