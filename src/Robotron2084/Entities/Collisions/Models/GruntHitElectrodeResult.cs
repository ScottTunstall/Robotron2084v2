using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Grunts;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>A grunt walked onto an electrode.</summary>
/// <param name="Grunt">The grunt.</param>
/// <param name="Electrode">The electrode it walked onto.</param>
internal sealed record GruntHitElectrodeResult(Grunt Grunt, Electrode Electrode) : ICollisionResult;
