using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.Spawning;

/// <summary>Chooses where on the playfield the things at the start of a wave are put.</summary>
public sealed class SpawnPlacement
{
    /// <summary>How many values a random byte can have.</summary>
    private const int RandomByteValues = 256;

    /// <summary>How many columns next to the right wall, and rows next to the bottom wall, a random place never reaches.</summary>
    private const int UnusedColumnsAndRows = 1;

    /// <summary>The play area inside the wall, in port pixels.</summary>
    private readonly Rectangle _playfieldBounds;

    /// <summary>Where each player starts, in port pixels.</summary>
    private readonly IReadOnlyList<IntVector2> _playerStarts;

    /// <summary>The field's random source.</summary>
    private readonly Random _random;

    /// <summary>Makes a placement that chooses spots inside a play area.</summary>
    /// <param name="random">The field's random source.</param>
    /// <param name="playfieldBounds">The play area inside the wall.</param>
    /// <param name="playerStarts">The top-left corner of each player, in port pixels.</param>
    public SpawnPlacement(Random random, Rectangle playfieldBounds, IReadOnlyList<IntVector2> playerStarts)
    {
        _random = random;
        _playfieldBounds = playfieldBounds;
        _playerStarts = playerStarts;
    }

    /// <summary>Picks a random place inside the wall for something of a given size.</summary>
    /// <param name="arcadeSize">How big it is, in arcade pixels.</param>
    /// <returns>Where its top-left corner goes, in port pixels.</returns>
    public IntVector2 PickRandomPosition((int Width, int Height) arcadeSize)
    {
        return PickRandomPosition(_random, _playfieldBounds, arcadeSize);
    }

    /// <summary>Picks a random place inside a wall for something of a given size, on a whole column and row.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    /// <param name="arcadeSize">How big it is, in arcade pixels.</param>
    /// <returns>Where its top-left corner goes, in port pixels.</returns>
    /// <remarks>
    ///     Disassembly: <c>COMPUTE_INITIAL_POSITION</c> (<c>$3199</c>). It picks from <c>$88</c> columns and <c>$D2</c> rows less the size, where the arcade has 137
    ///     columns and 211 rows inside its wall, so the last column and row are never used.
    /// </remarks>
    public static IntVector2 PickRandomPosition(Random random, Rectangle playfieldBounds, (int Width, int Height) arcadeSize)
    {
        var columns = ScreenSize.ToWholeColumns(playfieldBounds.Width) - UnusedColumnsAndRows - (arcadeSize.Width / ScreenSize.ArcadePixelsPerByte);
        var rows = ScreenSize.ToWholeRows(playfieldBounds.Height) - UnusedColumnsAndRows - arcadeSize.Height;
        return new IntVector2(
            playfieldBounds.X + ScreenSize.ToPortPixelsFromColumns(PickRandomPart(random, columns)),
            playfieldBounds.Y + ScreenSize.ToPortPixelsFromArcadePixels(PickRandomPart(random, rows)));
    }

    /// <summary>Picks a random whole number from 0 up to one less than <paramref name="count" />.</summary>
    /// <param name="count">How many numbers there are to pick from.</param>
    /// <remarks>
    ///     Disassembly: <c>MULTIPLY_A_BY_RANDOM_NUMBER</c> (<c>$D6AC</c>), the high byte of the count times a random byte. The arcade
    ///     adds 1 to the answer, which each caller here allows for.
    /// </remarks>
    public int PickRandomPart(int count)
    {
        return PickRandomPart(_random, count);
    }

    private static int PickRandomPart(Random random, int count)
    {
        return Math.Max(count, 0) * random.Next(RandomByteValues) / RandomByteValues;
    }

    /// <summary>Finds a random place that is outside every player's clear area, and is acceptable.</summary>
    /// <param name="arcadeSize">The thing's width and height, in arcade pixels.</param>
    /// <param name="playerClearArea">The box around each player to keep out of.</param>
    /// <param name="isAcceptable">A further test of the thing's box; null when there is none.</param>
    /// <remarks>
    ///     The arcade tries for ever. This tries <see cref="SpawnTuning.SpawnPlacementMaxAttempts" /> times and then checks the whole
    ///     play area spot by spot. Only if no place at all will do does it return a random one.
    /// </remarks>
    public IntVector2 FindPosition((int Width, int Height) arcadeSize, PlayerClearArea playerClearArea, Func<Rectangle, bool>? isAcceptable = null)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(arcadeSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(arcadeSize.Height);
        var placementParams = new PlacementParams(width, height, playerClearArea, isAcceptable);
        return PickRandomAllowedPosition(arcadeSize, placementParams)
               ?? FindFirstAllowedPosition(placementParams)
               ?? PickRandomPosition(arcadeSize);
    }

    /// <summary>Tries random places until one will do.</summary>
    /// <param name="arcadeSize">The thing's width and height, in arcade pixels.</param>
    /// <param name="placementParams">What the place must be like.</param>
    /// <returns>The place, or null when none of them would do.</returns>
    private IntVector2? PickRandomAllowedPosition((int Width, int Height) arcadeSize, PlacementParams placementParams)
    {
        for (var attempt = 0; attempt < SpawnTuning.SpawnPlacementMaxAttempts; attempt++)
        {
            var position = PickRandomPosition(arcadeSize);
            if (IsAllowed(position, placementParams))
                return position;
        }

        return null;
    }

    /// <summary>Checks the whole play area, a column and a row at a time, so that the search meets every place a random pick can.</summary>
    /// <param name="placementParams">What the place must be like.</param>
    /// <returns>The first place that will do, or null when there is none.</returns>
    private IntVector2? FindFirstAllowedPosition(PlacementParams placementParams)
    {
        var rowHeight = ScreenSize.ToPortPixelsFromArcadePixels(1);
        for (var y = _playfieldBounds.Y; y + placementParams.Height < _playfieldBounds.Bottom; y += rowHeight)
        {
            if (FindFirstAllowedPositionInRow(y, placementParams) is { } position)
                return position;
        }

        return null;
    }

    private IntVector2? FindFirstAllowedPositionInRow(int y, PlacementParams placementParams)
    {
        var columnWidth = ScreenSize.ToPortPixelsFromColumns(1);
        for (var x = _playfieldBounds.X; x + placementParams.Width < _playfieldBounds.Right; x += columnWidth)
        {
            var position = new IntVector2(x, y);
            if (IsAllowed(position, placementParams))
                return position;
        }

        return null;
    }

    /// <summary>Says whether a place will do: it is outside every player's clear area, and passes the further test.</summary>
    /// <param name="position">Where the thing's top-left corner would be.</param>
    /// <param name="placementParams">What the place must be like.</param>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked for every place tried: a LINQ lambda would capture the position and make a delegate each time.")]
    private bool IsAllowed(IntVector2 position, PlacementParams placementParams)
    {
        foreach (var playerStart in _playerStarts)
            if (placementParams.PlayerClearArea.Contains(position, playerStart))
                return false;

        return placementParams.IsAcceptable?.Invoke(new Rectangle(position.X, position.Y, placementParams.Width, placementParams.Height)) ?? true;
    }
}
