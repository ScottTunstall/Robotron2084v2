using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield.Spawning;

/// <summary>Finding a place for something when random picks do not.</summary>
public sealed class SpawnPlacementTests
{
    [Fact]
    public void WhenNoRandomPickWillDo_TheSearchFindsAPlaceOnASingleRow()
    {
        var bounds = new Rectangle(20, 30, 400, 300);
        var secondRow = bounds.Y + ScreenSize.ToPortPixelsFromArcadePixels(1);
        var spawnPlacement = new SpawnPlacement(new ZeroRandom(), bounds, []);

        var position = spawnPlacement.FindPosition((8, 8), default, box => box.Y == secondRow);

        Assert.Equal(new IntVector2(bounds.X, secondRow), position);
    }

    /// <summary>Picks the first of everything, so every random pick is the top-left corner.</summary>
    private sealed class ZeroRandom : Random
    {
        public override int Next(int maxValue)
        {
            return 0;
        }
    }
}
