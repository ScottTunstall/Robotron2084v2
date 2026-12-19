using Robotron2084.Core.Models;
using Robotron2084.Entities.Models;
using Robotron2084.Level.Models;
using Robotron2084.Waves.Models;

namespace Robotron2084.Level.Spawning.Models;

/// <summary>
///     One kind of robot that can come through a door in the playfield's wall: how many the wave holds back, how big one is
///     and how one is made there. Port only: the arcade has no doors (notes §157).
/// </summary>
/// <param name="Kind">The kind.</param>
/// <param name="ReserveCount">Reads how many of the kind the wave holds back.</param>
/// <param name="ArcadeSize">Its collision size in arcade pixels, so that it comes in inside the wall.</param>
/// <param name="Spawn">Puts one on the field, given the field and the place for its top-left corner.</param>
public sealed record DoorwayEntry(
    EnemyKind Kind,
    Func<WaveParams, int> ReserveCount,
    (int Width, int Height) ArcadeSize,
    Action<PlayField, IntVector2> Spawn);
