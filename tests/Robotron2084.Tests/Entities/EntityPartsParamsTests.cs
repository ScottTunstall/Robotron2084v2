using Microsoft.Xna.Framework;
using Robotron2084.Entities.ScoreBursts;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Graphics.Models;
using Xunit;

namespace Robotron2084.Tests.Entities;

public sealed class EntityPartsParamsTests
{
    private static readonly Func<Microsoft.Xna.Framework.Graphics.Texture2D> NoFrame = () => null!;

    [Fact]
    public void StripEffectMotionParams_RefusesASlopeBeyondOne()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StripEffectMotionParams(StripEffectKind.Appear, StripFanAxis.Rows, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StripEffectMotionParams(StripEffectKind.Appear, StripFanAxis.Rows, -2));
    }

    [Fact]
    public void StripEffectMotionParams_RefusesAnUndefinedKindOrAxis()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StripEffectMotionParams((StripEffectKind)99, StripFanAxis.Rows, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StripEffectMotionParams(StripEffectKind.Explode, (StripFanAxis)99, 0));
    }

    [Fact]
    public void StripEffectDrawingParams_RefusesNoWayToGetTheAnimationFrame()
    {
        Assert.Throws<ArgumentNullException>(() => new StripEffectDrawingParams(null!));
        Assert.NotNull(new StripEffectDrawingParams(NoFrame));
    }

    [Fact]
    public void ScoreBurstDisplayParams_RefusesMissingSpritesAndNegativePaletteIndices()
    {
        var textureSet = TestTextures.SharedTextureSet;
        Assert.Throws<ArgumentNullException>(() => new ScoreBurstDisplayParams(null!, [], null!, 1, 1));
        Assert.Throws<ArgumentNullException>(() => new ScoreBurstDisplayParams(textureSet, null!, null!, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScoreBurstDisplayParams(textureSet, [], null!, -1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScoreBurstDisplayParams(textureSet, [], null!, 1, -1));
    }

    [Fact]
    public void LargeTitleLetterAppearParams_RefusesAnEmptyMaskOrABadLetter()
    {
        Assert.Throws<ArgumentNullException>(() => new LargeTitleLetterAppearParams(null!, null!, new Point(10, 10), null!, Point.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LargeTitleLetterAppearParams(null!, null!, new Point(0, 10), [], Point.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LargeTitleLetterAppearParams(null!, null!, new Point(10, 0), [], Point.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new LargeTitleLetterAppearParams(null!, null!, new Point(10, 10), [new LetterSpan(-1, 3)], Point.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new LargeTitleLetterAppearParams(null!, null!, new Point(10, 10), [new LetterSpan(0, 0)], Point.Zero));
    }
}
