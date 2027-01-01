using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

public sealed class PlayFieldSpawnTests
{
    private static readonly Rectangle InnerBounds = PlayFieldBuilder.DefaultBounds;

    /// <summary>
    ///     ROM <c>$38FE</c>, the boxes at <c>$3924</c>, and the player at column <c>$4A</c>, row <c>$7C</c>. The row and column
    ///     limits below are each box's distance from the player.
    /// </summary>
    [Theory]
    [InlineData(1, 0x40, 0xB0, 0x1A, 0x7A)]
    [InlineData(2, 0x48, 0xA8, 0x1A, 0x7A)]
    [InlineData(3, 0x50, 0xA0, 0x2A, 0x6A)]
    [InlineData(4, 0x54, 0x9D, 0x30, 0x60)]
    [InlineData(5, 0x5D, 0x96, 0x35, 0x59)]
    [InlineData(9, 0x5D, 0x96, 0x35, 0x59)]
    [InlineData(10, 0x62, 0x94, 0x38, 0x5C)]
    [InlineData(40, 0x62, 0x94, 0x38, 0x5C)]
    public void NoGruntHulkTankOrElectrodeStartsInsideTheArcadesClearArea(int wave, int top, int bottom, int left, int right)
    {
        for (var seed = 1; seed <= 30; seed++)
        {
            var waveParams = new WaveParams(wave, 12, ElectrodeCount: 8, HulkCount: 6, TankCount: 3);
            var playField = new PlayFieldBuilder().WithParameters(waveParams).WithSeed(seed).Build();
            var entities = playField.PlayfieldEntities;
            var when = $"wave {wave} seed {seed}";
            Assert.All(entities.Grunts, grunt => Assert.False(IsInside(grunt, 0, 0), $"{when}: a grunt"));
            Assert.All(entities.Hulks, hulk => Assert.False(IsInside(hulk, 0, 1), $"{when}: a hulk"));
            Assert.All(entities.Tanks, tank => Assert.False(IsInside(tank, 0, 1), $"{when}: a tank"));
            Assert.All(entities.Electrodes, electrode => Assert.False(IsInside(electrode, 4, -3), $"{when}: an electrode"));

            bool IsInside(IEntity entity, int rowsSmaller, int rightColumnsWider)
            {
                var column = 0x4A + ((entity.Position.X - playField.Player.Position.X) / (double)ScreenSize.ToPortPixelsFromColumns(1));
                var row = 0x7C + ((entity.Position.Y - playField.Player.Position.Y) / (double)ScreenSize.ToPortPixelsFromArcadePixels(1));
                var leftColumnsSmaller = Math.Max(0, -rightColumnsWider);
                return row > top + rowsSmaller && row < bottom - rowsSmaller && column > left + leftColumnsSmaller && column < right + rightColumnsWider;
            }
        }
    }

    /// <summary>ROM <c>$38DC</c> and <c>$399F</c>: a grunt or an electrode is only put where there is nothing.</summary>
    [Fact]
    public void NothingIsUnderAGruntOrAnElectrodeAsAWaveStarts()
    {
        for (var seed = 1; seed <= 30; seed++)
        {
            var waveParams = new WaveParams(5, 15, ElectrodeCount: 12, MommyCount: 5, HulkCount: 6);
            var entities = new PlayFieldBuilder().WithParameters(waveParams).WithSeed(seed).Build().PlayfieldEntities;
            IEntity[] laid = [.. entities.Grunts, .. entities.Electrodes];
            IEntity[] others = [.. entities.Hulks, .. entities.FamilyList];
            for (var i = 0; i < laid.Length; i++)
                AssertNoneIsUnder(laid[i], laid.Skip(i + 1).Concat(others), seed);
        }
    }

    /// <summary>
    ///     ROM <c>$1B57</c>: 1 to 16 columns from a side wall, or 1 to 32 rows from the top or the bottom. On the right and at the
    ///     bottom that is counted from column <c>$8F</c> and row <c>$EA</c>, one short of the wall.
    /// </summary>
    [Fact]
    public void EveryBrainStartsNearAWall()
    {
        for (var seed = 1; seed <= 30; seed++)
            foreach (var brain in new PlayFieldBuilder().WithParameters(new WaveParams(5, BrainCount: 10)).WithSeed(seed).Build().PlayfieldEntities.Brains)
                AssertIsNearAWall(brain, seed);
    }

    /// <summary>ROM <c>$117D</c>: column <c>$09</c> or <c>$87</c>. The field starts at <c>$07</c>, and the right wall is <c>$90</c>.</summary>
    [Fact]
    public void EverySpheroidStartsBesideASideWall()
    {
        var columns = new HashSet<int>();
        for (var seed = 1; seed <= 30; seed++)
            foreach (var spheroid in new PlayFieldBuilder().WithParameters(new WaveParams(2, SpheroidCount: 3)).WithSeed(seed).Build().PlayfieldEntities.Spheroids)
                columns.Add((spheroid.Position.X - InnerBounds.X) / ScreenSize.ToPortPixelsFromColumns(1));

        var playfieldColumns = InnerBounds.Width / ScreenSize.ToPortPixelsFromColumns(1);
        Assert.Equal([2, playfieldColumns - 9], columns.Order());
    }

    /// <summary>ROM <c>$2FA0</c>, <c>LDD #$4A7C</c>: 1 column left of the middle and 5 rows above it.</summary>
    [Fact]
    public void ThePlayerStartsWithTheirBodyInTheMiddle()
    {
        var player = new PlayFieldBuilder().Build().Player;

        Assert.Equal(InnerBounds.Center.X - ScreenSize.ToPortPixelsFromColumns(1), player.Position.X);
        Assert.Equal(InnerBounds.Center.Y - ScreenSize.ToPortPixelsFromArcadePixels(5), player.Position.Y);
    }

    [Fact]
    public void Constructor_NoInitialSpawnOverlapsTheWall()
    {
        var playField = CreateField(4, 2, 2, 1, 6);

        AssertEveryEntityIsFullyInsidePlayArea(e => e.GetBounds(), playField.PlayfieldEntities.Electrodes);
    }

    [Fact]
    public void Constructor_NoTwoElectrodesOverlap()
    {
        var playField = CreateField(4, 2, 2, 1, 6);
        var electrodes = playField.PlayfieldEntities.Electrodes;

        for (var i = 0; i < electrodes.Count; i++)
            for (var j = i + 1; j < electrodes.Count; j++)
                Assert.False(electrodes[i].GetBounds().Intersects(electrodes[j].GetBounds()),
                    $"electrodes {i} and {j} overlap");
    }

    [Fact]
    public void Constructor_SpawnsExactlyTheParameterCounts()
    {
        var playField = CreateField(4, 2, 2, 1, 6);

        Assert.Equal(6, playField.PlayfieldEntities.Electrodes.Count(entity => !entity.IsDead()));
        Assert.Equal(4, playField.PlayfieldEntities.Grunts.Count(entity => !entity.IsDead()));
        Assert.Equal(2, playField.PlayfieldEntities.Hulks.Count(entity => !entity.IsDead()));
        Assert.Equal(2, playField.PlayfieldEntities.Spheroids.Count(entity => !entity.IsDead()));
        Assert.Equal(1, playField.PlayfieldEntities.Quarks.Count(entity => !entity.IsDead()));
        Assert.Equal(0, playField.PlayfieldEntities.Enforcers.Count(entity => !entity.IsDead())); // only dropped by spheroids later
        Assert.Equal(0, playField.PlayfieldEntities.Tanks.Count(entity => !entity.IsDead())); // only dropped by quarks later
    }

    private static void AssertNoneIsUnder(IEntity entity, IEnumerable<IEntity> others, int seed)
    {
        foreach (var other in others)
            Assert.False(entity.GetBounds().Intersects(other.GetBounds()), $"seed {seed}: {entity} is on {other}");
    }

    private static void AssertIsNearAWall(IEntity brain, int seed)
    {
        var columnWidth = ScreenSize.ToPortPixelsFromColumns(1);
        var rowHeight = ScreenSize.ToPortPixelsFromArcadePixels(1);
        var bounds = brain.GetBounds();
        var columns = Math.Min(bounds.X - InnerBounds.X, InnerBounds.Right - columnWidth - bounds.Right) / columnWidth;
        var rows = Math.Min(bounds.Y - InnerBounds.Y, InnerBounds.Bottom - rowHeight - bounds.Bottom) / rowHeight;
        Assert.True(columns is >= 1 and <= 16 || rows is >= 1 and <= 32, $"seed {seed}: a brain {columns} columns and {rows} rows from the walls");
    }

    private static void AssertEveryEntityIsFullyInsidePlayArea<T>(Func<T, Rectangle> bounds, IReadOnlyList<T> entities)
        where T : IEntity
    {
        // Every entity must be contained in the play area (i.e. not overlap the wall ring).
        foreach (var entity in entities)
        {
            var b = bounds(entity);
            Assert.True(
                InnerBounds.X <= b.X && b.Right <= InnerBounds.Right && InnerBounds.Y <= b.Y &&
                b.Bottom <= InnerBounds.Bottom,
                $"{typeof(T).Name} overlaps the wall: {b}");
        }
    }

    private static PlayField CreateField(int grunts, int hulks, int spheroids, int quarks, int electrodes)
    {
        var waveParams = new WaveParams(
            1,
            grunts,
            ElectrodeCount: electrodes,
            HulkCount: hulks,
            SpheroidCount: spheroids,
            QuarkCount: quarks);

        return new PlayFieldBuilder().WithParameters(waveParams).WithBounds(InnerBounds).WithSeed(1234).Build();
    }
}
