using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Players;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>A player walked onto an electrode.</summary>
/// <param name="Electrode">The electrode the player touched.</param>
/// <param name="Player">The player who touched it.</param>
internal sealed record PlayerHitElectrodeResult(Electrode Electrode, Player Player) : ICollisionResult;
