using Robotron2084.Entities.Players;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>A player touched something that kills on contact.</summary>
/// <param name="DeadEntity">What the player touched.</param>
/// <param name="Player">The player who touched it.</param>
internal sealed record PlayerTouchedDeadThingResult(IEntity DeadEntity, Player Player) : ICollisionResult;
