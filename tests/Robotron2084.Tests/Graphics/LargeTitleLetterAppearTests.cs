using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Xunit;

namespace Robotron2084.Tests.Graphics;

/// <summary>The big ROBOTRON letters coming into view one at a time (ROM <c>RRLOG.ASM</c> <c>WDONE</c>).</summary>
public sealed class LargeTitleLetterAppearTests
{
    [Fact]
    public void ALetterStartsEveryEightArcadeFrames_BeginningWithTheFirstAtOnce()
    {
        var largeTitleLetterAppear = CreateAppear(9);
        Assert.Equal(1, Started(largeTitleLetterAppear, 1));

        largeTitleLetterAppear = CreateAppear(9);
        Assert.Equal(1, Started(largeTitleLetterAppear, ArcadeClock.ToPortTicksRoundedUp(7)));

        largeTitleLetterAppear = CreateAppear(9);
        Assert.Equal(2, Started(largeTitleLetterAppear, ArcadeClock.ToPortTicksRoundedUp(8)));

        largeTitleLetterAppear = CreateAppear(9);
        Assert.Equal(9, Started(largeTitleLetterAppear, ArcadeClock.ToPortTicksRoundedUp(8 * 8)));
    }

    [Fact]
    public void AWordWithNoLetters_IsFinishedAtOnce()
    {
        Assert.True(CreateAppear(0).IsFinished());
    }

    [Fact]
    public void TheLetters_AreTheRunsOfColumnsThatHaveSomethingDrawnInThem()
    {
        bool[] columns = [false, true, true, false, false, true, false, true, true, true];

        Assert.Equal(
            [new LetterSpan(1, 2), new LetterSpan(5, 1), new LetterSpan(7, 3)],
            LargeTitleLetterAppear.FindLetters(columns));
    }

    [Fact]
    public void TheNextThingGoesUp_ThirtyTwoArcadeFramesAfterTheLastLetterStarts()
    {
        var largeTitleLetterAppear = CreateAppear(9);
        var ticks = ArcadeClock.ToPortTicksRoundedUp(8 * 8 + 0x20);

        for (var tick = 0; tick < ticks - 1; tick++)
            largeTitleLetterAppear.Update();

        Assert.False(largeTitleLetterAppear.IsFinished());
        largeTitleLetterAppear.Update();
        Assert.True(largeTitleLetterAppear.IsFinished());
    }

    private static LargeTitleLetterAppear CreateAppear(int letterCount)
    {
        var textureSet = TestTextures.SharedTextureSet;
        return new LargeTitleLetterAppear(new LargeTitleLetterAppearParams(
            textureSet.LargeTitleLettersRimTexture,
            textureSet.LargeTitleLettersCoreTexture,
            new Point(200, 29),
            [.. Enumerable.Range(0, letterCount).Select(index => new LetterSpan(index * 25, 20))],
            new Point(0, 0)));
    }

    private static int Started(LargeTitleLetterAppear largeTitleLetterAppear, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            largeTitleLetterAppear.Update();

        return largeTitleLetterAppear.GetStartedLetterCount();
    }
}
