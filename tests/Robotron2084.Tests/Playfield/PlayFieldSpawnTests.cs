using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

public sealed class PlayFieldSpawnTests
{
    public static readonly Rectangle InnerBounds = PlayFieldBuilder.DefaultBounds;

    [Fact]
    public void Constructor_InitialSpawnsRespectMinimumDistancesFromPlayer()
    {
        var playField = CreateField(4, 2, 2, 1, 6);
        var playerStart = playField.Player.Position;

        AssertAllAreFartherThan(playField.PlayfieldEntities.Electrodes, playerStart, SpawnTuning.ElectrodeMinDistanceFromPlayer);
        AssertAllAreFartherThan(playField.PlayfieldEntities.Grunts, playerStart, SpawnTuning.GruntMinDistanceFromPlayer);
        AssertAllAreFartherThan(playField.PlayfieldEntities.Hulks, playerStart, SpawnTuning.HulkMinDistanceFromPlayer);
        AssertAllAreFartherThan(playField.PlayfieldEntities.Spheroids, playerStart, SpheroidTuning.MinDistanceFromPlayer);
        // Quarks are EXCLUDED: the ROM ($4B48-4B5A) spawns them on the top or
        // bottom wall with a uniform X — no minimum-distance rule (notes 28).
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
        IReadOnlyList<Electrode> electrodes = playField.PlayfieldEntities.Electrodes;

        for (var i = 0; i < electrodes.Count; i++)
            for (var j = i + 1; j < electrodes.Count; j++)
                Assert.False(electrodes[i].GetBounds().Intersects(electrodes[j].GetBounds()),
                    $"electrodes {i} and {j} overlap");
    }

    [Fact]
    public void Constructor_QuarksSpawnOnTheTopOrBottomWall()
    {
        var playField = CreateField(0, 0, 0, 3, 0);
        var bounds = playField.PlayfieldWall.PlayfieldBounds;

        Assert.Equal(3, playField.PlayfieldEntities.Quarks.Count(entity => !entity.IsDead()));
        foreach (var quark in playField.PlayfieldEntities.Quarks)
        {
            var bottomEdgeY = bounds.Bottom - quark.GetBounds().Height;
            Assert.True(quark.GetBounds().Y == bounds.Y || quark.GetBounds().Y == bottomEdgeY,
                $"quark at y {quark.GetBounds().Y} is not on a wall edge (top {bounds.Y}, bottom {bottomEdgeY})");
            Assert.InRange(quark.GetBounds().X, bounds.X, bounds.Right - quark.GetBounds().Width);
        }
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

    private static void AssertAllAreFartherThan<T>(IReadOnlyList<T> entities, IntVector2 playerStart,
        int minArcadePixels)
        where T : IEntity
    {
        var minSquared = ScreenSize.ToPortPixelsFromArcadePixels(minArcadePixels) *
                         (long)ScreenSize.ToPortPixelsFromArcadePixels(minArcadePixels);
        foreach (var entity in entities)
            Assert.True(IntVector2.ComputeDistanceSquared(entity.Position, playerStart) > minSquared,
                $"{typeof(T).Name} spawned too close to the player start");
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
            HulkCount: hulks,
            SpheroidCount: spheroids,
            QuarkCount: quarks,
            ElectrodeCount: electrodes,
            MaxEnforcersPerSpheroid: 2,
            MaxTanksPerQuark: 2,
            EnemySpeedBonus: 0);

        return new PlayFieldBuilder().WithParameters(waveParams).WithBounds(InnerBounds).WithSeed(1234).Build();
    }
}
