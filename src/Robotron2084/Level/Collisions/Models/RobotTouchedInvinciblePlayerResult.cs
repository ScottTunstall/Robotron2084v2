using Robotron2084.Entities;
using Robotron2084.Level.Models;

namespace Robotron2084.Level.Collisions.Models;

/// <summary>A robot or an electrode touched a player who is protected after a death.</summary>
/// <param name="Robot">The robot or electrode.</param>
/// <param name="RobotKindRow">The registry row of the robot's kind, which says how it dies.</param>
/// <param name="Player">The protected player.</param>
internal sealed record RobotTouchedInvinciblePlayerResult(IEntity Robot, RobotKindRow RobotKindRow, Player Player) : CollisionResult;
