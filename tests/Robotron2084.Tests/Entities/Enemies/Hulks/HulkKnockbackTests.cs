using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Hulks;

/// <summary>
///     Hulk laser knockback (ROM RRH11 HULKIL): the hulk is
///     indestructible and is pushed along the laser's direction PER AXIS at ROM
///     magnitudes (<c>$00B6</c>): X = ±1 column, doubled to ±2 by a sign bit (50%);
///     Y = ±1 row, doubled to ±2 when a random byte is below $C0 (75%). A shove
///     that would put it in the wall does not move it.
///     All magnitudes here are in internal px (1 arcade px = ScreenSize.ToPortPixelsFromArcadePixels(1)).
/// </summary>
public sealed class HulkKnockbackTests
{
    [Fact]
    public void Hulk_Knockback_DoesNotMoveItIntoTheWall()
    {
        var playField = CreateField();
        var b = playField.PlayfieldWall.PlayfieldBounds;
        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.HulkCollisionSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.HulkCollisionSize.Height);

        // Top-left corner, pushed outward (up-left): the hulk may sit on the
        // wall but never leave the field.
        var hulk = new Hulk(TestEntityParams.Create(new Random(7)), new IntVector2(b.X, b.Y), 2, () => new IntVector2(b.X, b.Y));
        playField.PlayfieldEntities.Hulks.Add(hulk);
        playField.SkipWaveStart();
        playField.Update(new GameTime());

        for (var i = 0; i < 50; i++)
        {
            hulk.ApplyKnockback(Direction8.UpLeft);
            Assert.InRange(hulk.Position.X, b.X, b.Right - width);
            Assert.InRange(hulk.Position.Y, b.Y, b.Bottom - height);
        }

        Assert.Equal(new IntVector2(b.X, b.Y), hulk.Position);
    }

    [Fact]
    public void Hulk_Knockback_UsesOnlyTheArcadePerAxisMagnitudes_OnAllEightDirections()
    {
        var playField = CreateField();

        // ROM HULKIL: each active axis moves by exactly ±1 or ±2 columns (X) /
        // ±1 or ±2 rows (Y); the inactive axis never moves.
        int[] sizesX = [ScreenSize.ToPortPixelsFromColumns(1), ScreenSize.ToPortPixelsFromColumns(2)];
        int[] sizesY = [ScreenSize.ToPortPixelsFromArcadePixels(1), ScreenSize.ToPortPixelsFromArcadePixels(2)];

        foreach (var direction in Enum.GetValues<Direction8>())
        {
            var unit = direction.ToIntVector();
            var observed = GetKnockbacks(playField, direction);

            AssertDistancesAreTheArcades([.. observed.Select(d => d.X)], unit.X, sizesX, $"dx for {direction}");
            AssertDistancesAreTheArcades([.. observed.Select(d => d.Y)], unit.Y, sizesY, $"dy for {direction}");
        }
    }

    /// <summary>Hits a hulk 400 times from the middle of the playfield, and gets every distance a hit moved it.</summary>
    private static HashSet<IntVector2> GetKnockbacks(PlayField playField, Direction8 direction)
    {
        var spot = Center(playField);
        var hulk = new Hulk(TestEntityParams.Create(new Random(1000 + (int)direction)), spot, 2, () => spot);
        playField.PlayfieldEntities.Hulks.Add(hulk);
        playField.SkipWaveStart();
        playField.Update(new GameTime()); // caches the playfield bounds

        var observed = new HashSet<IntVector2>();
        for (var i = 0; i < 400; i++)
        {
            hulk.MoveTo(spot); // reset each hit so the hulk never drifts toward a wall
            hulk.ApplyKnockback(direction);
            observed.Add(hulk.Position - spot);
        }

        return observed;
    }

    private static void AssertDistancesAreTheArcades(int[] distances, int unit, int[] sizes, string name)
    {
        if (unit == 0)
        {
            Assert.All(distances, distance => Assert.True(distance == 0, $"{name}: {distance}"));
            return;
        }

        Assert.All(distances, distance => Assert.True(sizes.Contains(Math.Abs(distance)), $"{name}: {distance}"));

        // 400 seeded hits: the small AND the large magnitude must both
        // appear on every active axis (P(missing one) <= 0.75^400).
        Assert.All(sizes, size => Assert.Contains(unit * size, distances));
    }

    /// <summary>The field centre — far enough from every wall that clamping never interferes.</summary>
    private static IntVector2 Center(PlayField playField)
    {
        var b = playField.PlayfieldWall.PlayfieldBounds;
        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.HulkCollisionSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.HulkCollisionSize.Height);
        return new IntVector2(b.X + b.Width / 2 - width / 2, b.Y + b.Height / 2 - height / 2);
    }

    private static PlayField CreateField()
    {
        var waveParams = new WaveParams(
            1,
            ElectrodeCount: 0,
            HulkCount: 0,
            SpheroidCount: 0,
            QuarkCount: 0);
        return new PlayFieldBuilder().WithParameters(waveParams).WithSeed(1).Build();
    }
}
