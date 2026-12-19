using Robotron2084.Entities.Enemy.Electrodes;
using Robotron2084.Entities.Enemy.Hulks;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>A hulk walked onto an electrode.</summary>
/// <param name="Hulk">The hulk.</param>
/// <param name="Electrode">The electrode it walked onto.</param>
internal sealed record HulkHitElectrodeResult(Hulk Hulk, Electrode Electrode) : CollisionResult;
