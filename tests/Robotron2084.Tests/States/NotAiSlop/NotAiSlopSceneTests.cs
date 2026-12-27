using Robotron2084.Core;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.States.NotAiSlop;
using Robotron2084.States.NotAiSlop.Models;
using Xunit;

namespace Robotron2084.Tests.States.NotAiSlop;

/// <summary>A brain brings the last letter, puts it in its place and then stands still. Port only.</summary>
public sealed class NotAiSlopSceneTests
{
    /// <summary>More ticks than any part of the scene takes.</summary>
    private const int MaxPhaseTicks = 1000;

    private static readonly NotAiSlopTextSizes TextSizes =
        new(HeartOffset: 200, HeartLineWidth: 214, LetterOffset: 120, LetterLineWidth: 130);

    private readonly NotAiSlopScene _scene = new(TextSizes);

    [Fact]
    public void BothLinesAreInTheMiddle_WithTheHeartAtTheEndOfTheTopOne()
    {
        Assert.Equal((ScreenSize.Width - TextSizes.HeartLineWidth) / 2, _scene.HeartLinePosition.X);
        Assert.Equal((ScreenSize.Width - TextSizes.LetterLineWidth) / 2, _scene.LetterLinePosition.X);
        Assert.Equal(TextSizes.HeartOffset, _scene.HeartPosition.X - _scene.HeartLinePosition.X);
        Assert.Equal(_scene.HeartLinePosition.Y, _scene.HeartPosition.Y);
        Assert.True(_scene.HeartLinePosition.Y < _scene.BrainBounds.Top, "the brain's head is in the top line");
    }

    [Fact]
    public void AtTheStart_TheBrainAndItsLetterAreOffTheRightOfTheScreen()
    {
        Assert.True(_scene.BrainBounds.Left >= ScreenSize.Width);
        Assert.True(_scene.GetLetterPosition().X >= ScreenSize.Width);
    }

    [Fact]
    public void TheBrainWalksLeft_WithTheLetterInItsHand_UntilTheLetterIsOverItsPlace()
    {
        var handOffset = _scene.BrainBounds.X - _scene.GetLetterPosition().X;
        var brainX = _scene.BrainBounds.X;
        for (var tick = 0; tick < MaxPhaseTicks && _scene.Phase == NotAiSlopPhase.CarryingLetter; tick++)
        {
            _scene.Update();

            Assert.True(_scene.BrainBounds.X <= brainX, "the brain walked back to the right");
            Assert.Equal(handOffset, _scene.BrainBounds.X - _scene.GetLetterPosition().X);
            brainX = _scene.BrainBounds.X;
        }

        Assert.Equal(NotAiSlopPhase.PuttingLetterDown, _scene.Phase);
        Assert.Equal(_scene.LetterRestingPosition.X, _scene.GetLetterPosition().X);
        Assert.True(_scene.GetLetterPosition().Y < _scene.LetterRestingPosition.Y, "the letter is not held above its place");
    }

    [Fact]
    public void OnceTheLetterIsInItsPlace_TheBrainStandsStillFacingThePlayer_ForThreeSeconds()
    {
        UpdateUntil(NotAiSlopPhase.StandingStill);

        var brainBounds = _scene.BrainBounds;
        Assert.Equal(_scene.LetterRestingPosition, _scene.GetLetterPosition());
        Assert.Equal(Brain.GetWalkAnimationFrameIndex(WalkSequence.Down, 0), _scene.GetBrainAnimationFrameIndex());
        for (var tick = 0; tick < 3 * ArcadeClock.PortTicksPerSecond; tick++)
        {
            Assert.False(_scene.IsOver());
            _scene.Update();
        }

        Assert.True(_scene.IsOver());
        Assert.Equal(brainBounds, _scene.BrainBounds);
        Assert.Equal(_scene.LetterRestingPosition, _scene.GetLetterPosition());
    }

    /// <summary>Moves the scene on until a part of it begins.</summary>
    private void UpdateUntil(NotAiSlopPhase phase)
    {
        for (var tick = 0; tick < MaxPhaseTicks && _scene.Phase != phase; tick++)
            _scene.Update();

        Assert.Equal(phase, _scene.Phase);
    }
}
