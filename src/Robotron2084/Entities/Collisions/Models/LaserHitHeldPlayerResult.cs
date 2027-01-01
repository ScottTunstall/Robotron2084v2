using Robotron2084.Entities.Players;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>
///     A player's laser hit the other player while a brain held them to turn them into a prog (port only, notes §158).
/// </summary>
/// <param name="PlayerLaser">The laser that hit.</param>
/// <param name="Player">The player the brain holds.</param>
internal sealed record LaserHitHeldPlayerResult(PlayerLaser PlayerLaser, Player Player) : ICollisionResult;
