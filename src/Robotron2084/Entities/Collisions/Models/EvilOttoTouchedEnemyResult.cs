using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Playfield.Models;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>Port only. An EvilOtto touched an enemy that dies of it: an electrode, or any robot but a hulk.</summary>
/// <param name="EvilOtto">The EvilOtto.</param>
/// <param name="Enemy">The enemy it touched.</param>
/// <param name="EnemyKindRow">The registry row of the enemy's kind, which says how it dies.</param>
internal sealed record EvilOttoTouchedEnemyResult(EvilOtto EvilOtto, IEntity Enemy, EnemyKindRow EnemyKindRow) : ICollisionResult;
