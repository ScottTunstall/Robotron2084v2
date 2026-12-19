using Robotron2084.Entities.Enemy;
using Robotron2084.Entities.Enemy.BerzerkRobots;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>Port only. A BerzerkRobot walked onto an electrode.</summary>
/// <param name="BerzerkRobot">The robot.</param>
/// <param name="Electrode">The electrode it touched.</param>
internal sealed record BerzerkRobotHitElectrodeResult(BerzerkRobot BerzerkRobot, Electrode Electrode) : CollisionResult;
