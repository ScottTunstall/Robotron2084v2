using Robotron2084.Entities.Enemies.Brains;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>A brain was shot while it was reprogramming a family member.</summary>
/// <param name="Brain">The dead brain.</param>
internal sealed record BrainLostVictimResult(Brain Brain) : ICollisionResult;
