using Robotron2084.Entities.Enemy.Electrodes;
using Robotron2084.Entities.Enemy.Grunts;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>A grunt walked onto an electrode.</summary>
/// <param name="Grunt">The grunt.</param>
/// <param name="Electrode">The electrode it walked onto.</param>
internal sealed record GruntHitElectrodeResult(Grunt Grunt, Electrode Electrode) : CollisionResult;
