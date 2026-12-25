using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.HunterKillers;
using Robotron2084.Graphics;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.HunterKillers;

/// <summary>The flames under a hunter killer's engines.</summary>
public sealed class HunterKillerFlamesTests
{
    /// <summary>How wide every hunter killer sprite is, in arcade pixels.</summary>
    private const int SpriteWidthArcadePixels = 42;

    private static readonly IntVector2 Spot = new(100, 60);

    [Theory]
    [InlineData(WalkSequence.Up, 2)]
    [InlineData(WalkSequence.Down, 2)]
    [InlineData(WalkSequence.Left, 1)]
    [InlineData(WalkSequence.Right, 1)]
    public void ThereIsAFlameUnderEachEngineThatCanBeSeen(WalkSequence walkSequence, int engines)
    {
        Assert.Equal(engines, HunterKillerFlames.GetFlameBounds(Spot, walkSequence).Length);
    }

    [Fact]
    public void TheFlamesFlyingLeftAreTheMirrorOfTheFlamesFlyingRight()
    {
        var left = Assert.Single(HunterKillerFlames.GetFlameBounds(Spot, WalkSequence.Left));
        var right = Assert.Single(HunterKillerFlames.GetFlameBounds(Spot, WalkSequence.Right));

        AssertMirrored(left, right);
    }

    [Theory]
    [InlineData(WalkSequence.Up)]
    [InlineData(WalkSequence.Down)]
    public void TheTwoEnginesFlamesAreTheMirrorOfEachOther(WalkSequence walkSequence)
    {
        var flameBounds = HunterKillerFlames.GetFlameBounds(Spot, walkSequence);

        AssertMirrored(flameBounds[0], flameBounds[1]);
    }

    [Fact]
    public void TheFlamesMoveWithTheHunterKiller()
    {
        IntVector2 step = new(8, 4);
        var before = HunterKillerFlames.GetFlameBounds(Spot, WalkSequence.Down);
        var after = HunterKillerFlames.GetFlameBounds(Spot + step, WalkSequence.Down);

        Assert.Equal(before.Select(bounds => new Rectangle(bounds.X + step.X, bounds.Y + step.Y, bounds.Width, bounds.Height)), after);
    }

    [Fact]
    public void TheFlamesFlickerThroughEveryAnimationFrame_ThenStartAgain()
    {
        TextureSet textureSet = new(new DistinctTextureSource());
        HunterKillerFlames flames = new(textureSet);
        var animationFrameCount = textureSet.HunterKillerFlameAnimationFrameTextures.Length;
        List<int> shown = [flames.AnimationFrameIndex];
        var ticks = ArcadeClock.ToClockUnits(HunterKillerTuning.FlameAnimationIntervalArcadeFrames * animationFrameCount) /
                    ArcadeClock.UnitsPerPortTick;

        for (var tick = 0; tick <= ticks; tick++)
        {
            flames.Tick();
            if (flames.AnimationFrameIndex != shown[^1])
                shown.Add(flames.AnimationFrameIndex);
        }

        Assert.Equal([.. Enumerable.Range(0, animationFrameCount), 0], shown);
    }

    /// <summary>Checks that two flames are the same distance in from opposite sides of the sprite, and level with each other.</summary>
    private static void AssertMirrored(Rectangle left, Rectangle right)
    {
        var spriteRight = Spot.X + ScreenSize.ToPortPixelsFromArcadePixels(SpriteWidthArcadePixels);
        Assert.Equal(left.X - Spot.X, spriteRight - right.Right);
        Assert.Equal(left.Y, right.Y);
        Assert.Equal(left.Size, right.Size);
    }
}
