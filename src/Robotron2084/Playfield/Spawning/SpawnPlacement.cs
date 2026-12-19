using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.Spawning;

/// <summary>Chooses where on the playfield the things at the start of a wave are put.</summary>
public sealed class SpawnPlacement
{
    /// <summary>
    ///     How many port pixels the search for a spot moves on by each time when it has to check them all. It is small
    ///     enough to find a gap between two obstacles.
    /// </summary>
    private const int GridScanStep = 4;

    /// <summary>The random number is drawn from 0 up to one less than this, when it is checked against a percentage.</summary>
    private const int PercentMaxExclusive = 100;

    /// <summary>How big a spot to look for when the thing being put down does not say, in port pixels.</summary>
    private static readonly int EntitySize = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EntitySizeArcadePixels);

    /// <summary>How many edges the playfield has to pick from.</summary>
    private static readonly int PlayfieldEdgeCount = Enum.GetValues<PlayfieldEdge>().Length;

    /// <summary>The play area inside the wall, in port pixels.</summary>
    private readonly Rectangle _playfieldBounds;

    /// <summary>The field's random source.</summary>
    private readonly Random _random;

    /// <summary>Makes a placement that chooses spots inside a play area.</summary>
    /// <param name="random">The field's random source.</param>
    /// <param name="playfieldBounds">The play area inside the wall.</param>
    public SpawnPlacement(Random random, Rectangle playfieldBounds)
    {
        _random = random;
        _playfieldBounds = playfieldBounds;
    }

    /// <summary>Finds a random spot that a standard-sized thing could be put on.</summary>
    /// <param name="isAcceptable">Says whether a spot's box is acceptable.</param>
    public IntVector2 FindSpawnPoint(Func<Rectangle, bool> isAcceptable)
    {
        return FindSpawnPoint(isAcceptable, EntitySize);
    }

    /// <summary>Finds a random spot, wholly inside the play area, that is acceptable for a square thing of a given size.</summary>
    /// <param name="isAcceptable">Says whether a spot's box is acceptable.</param>
    /// <param name="size">The side of the square, in port pixels.</param>
    /// <param name="candidateSource">Offers a spot to try each time, or null to try any spot.</param>
    /// <remarks>
    ///     It tries random spots up to <see cref="SpawnTuning.SpawnPlacementMaxAttempts" /> times, then checks the whole play
    ///     area spot by spot. Either way it
    ///     only returns a spot that <paramref name="isAcceptable" /> accepts, so that nothing is put on top of an electrode
    ///     (notes §88). Only if no spot at all is
    ///     acceptable does it return a random one.
    /// </remarks>
    public IntVector2 FindSpawnPoint(Func<Rectangle, bool> isAcceptable, int size,
        Func<IntVector2?>? candidateSource = null)
    {
        for (var attempt = 0; attempt < SpawnTuning.SpawnPlacementMaxAttempts; attempt++)
        {
            var candidate = candidateSource?.Invoke() ?? PickRandomPointInside(size);
            if (isAcceptable(new Rectangle(candidate.X, candidate.Y, size, size)))
                return candidate;
        }

        // Last resort: one pixel at a time so a gap between two obstacles cannot be stepped over.
        for (var y = _playfieldBounds.Y; y + size <= _playfieldBounds.Bottom; y += GridScanStep)
            for (var x = _playfieldBounds.X; x + size <= _playfieldBounds.Right; x += GridScanStep)
                if (isAcceptable(new Rectangle(x, y, size, size)))
                    return new IntVector2(x, y);

        // Nothing fits (a degenerate field): a predicate failure here must still return SOMETHING.
        return PickRandomPointInside(size);
    }

    /// <summary>Finds a random spot that is far enough from a point, such as where the player starts.</summary>
    /// <param name="avoidedPosition">The point to keep away from, in port pixels.</param>
    /// <param name="minDistanceArcadePixels">How far away the spot must be, in arcade pixels.</param>
    /// <param name="isAlsoAcceptable">A further test of a candidate's box; null when being far enough is all that is asked.</param>
    public IntVector2 FindSpawnPointAwayFrom(IntVector2 avoidedPosition, int minDistanceArcadePixels,
        Func<Rectangle, bool>? isAlsoAcceptable = null)
    {
        return FindSpawnPoint(candidateBounds =>
            IsFarEnough(candidateBounds, avoidedPosition, minDistanceArcadePixels) && (isAlsoAcceptable?.Invoke(candidateBounds) ?? true));
    }

    /// <summary>Finds a spot for a spheroid. Spheroids like to start near a wall, so most of the spots tried are close to one.</summary>
    /// <param name="isAcceptable">Says whether a spot's box is acceptable.</param>
    /// <remarks>
    ///     The share of spots tried near a wall is <see cref="SpheroidTuning.NearWallBiasPercent" />, and how near is
    ///     <see cref="SpheroidTuning.NearWallBiasDistance" />. The rest are anywhere.
    /// </remarks>
    public IntVector2 FindSpheroidSpawnPoint(Func<Rectangle, bool> isAcceptable)
    {
        return FindSpawnPoint(isAcceptable, EntitySize, () => PickRandomSpheroidCandidate());
    }

    /// <summary>Finds a spot for a spheroid (see <see cref="FindSpheroidSpawnPoint" />) that is far enough from a point.</summary>
    /// <param name="avoidedPosition">The point to keep away from, in port pixels.</param>
    /// <param name="minDistanceArcadePixels">How far away the spot must be, in arcade pixels.</param>
    public IntVector2 FindSpheroidSpawnPointAwayFrom(IntVector2 avoidedPosition, int minDistanceArcadePixels)
    {
        return FindSpheroidSpawnPoint(candidateBounds => IsFarEnough(candidateBounds, avoidedPosition, minDistanceArcadePixels));
    }

    /// <summary>Says whether a candidate box's top-left corner is more than the given distance from a point.</summary>
    /// <param name="candidateBounds">The candidate's box, in port pixels.</param>
    /// <param name="avoidedPosition">The point to keep away from.</param>
    /// <param name="minDistanceArcadePixels">The distance, in arcade pixels.</param>
    private static bool IsFarEnough(Rectangle candidateBounds, IntVector2 avoidedPosition, int minDistanceArcadePixels)
    {
        return new IntVector2(candidateBounds.X, candidateBounds.Y).IsFartherThan(avoidedPosition,
            ScreenSize.ToPortPixelsFromArcadePixels(minDistanceArcadePixels));
    }

    /// <summary>Picks a random number from a start up to, but not including, an end. When there is no room (the end is before the start), it is the start.</summary>
    /// <param name="start">The first number there can be.</param>
    /// <param name="end">The number the pick stays below.</param>
    private int NextInRange(int start, int end)
    {
        return end >= start ? _random.Next(start, end) : start;
    }

    /// <summary>Picks a random spot where a square of the given size fits inside the play area.</summary>
    /// <param name="size">The side of the square, in port pixels.</param>
    private IntVector2 PickRandomPointInside(int size)
    {
        return new IntVector2(
            NextInRange(_playfieldBounds.X, _playfieldBounds.Right - size),
            NextInRange(_playfieldBounds.Y, _playfieldBounds.Bottom - size));
    }

    /// <summary>Picks a spot to try for a spheroid. Usually it is near a wall.</summary>
    private IntVector2 PickRandomSpheroidCandidate()
    {
        if (_random.Next(PercentMaxExclusive) >= SpheroidTuning.NearWallBiasPercent)
            return PickRandomPointInside(EntitySize);

        var bias = ScreenSize.ToPortPixelsFromArcadePixels(SpheroidTuning.NearWallBiasDistance);
        var inner = _playfieldBounds;
        var x = NextInRange(inner.X, inner.Right - EntitySize);
        var y = NextInRange(inner.Y, inner.Bottom - EntitySize);
        switch ((PlayfieldEdge)_random.Next(PlayfieldEdgeCount))
        {
            case PlayfieldEdge.Top:
                y = _random.Next(inner.Y, inner.Y + bias);
                break;

            case PlayfieldEdge.Bottom:
                y = _random.Next(inner.Bottom - bias - EntitySize, inner.Bottom - EntitySize);
                break;

            case PlayfieldEdge.Left:
                x = _random.Next(inner.X, inner.X + bias);
                break;

            case PlayfieldEdge.Right:
                x = _random.Next(inner.Right - bias - EntitySize, inner.Right - EntitySize);
                break;

            default:
                throw new InvalidOperationException("A random edge was picked that is not an edge of the playfield.");
        }

        return new IntVector2(x, y);
    }
}
