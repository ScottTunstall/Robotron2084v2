using Robotron2084.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.Attract;

/// <summary>
///     RRTABLE's <c>FRAMER</c> (notes §98.5) — the high score page's frame is DRAWN: two
///     strokes a fiftieth of a second grow it from (col 62, row 125)-(col 89, row 127) out to the
///     terminal point $060D = (col 6, row 13), and then the same walk runs again in flavour
///     0 (black) up to $0E1D = (col 14, row 29), leaving the hatched band between them.
///     Both passes draw their first two strokes before the first sleep.
/// </summary>
public sealed class HighScoreFrameAnimationTests
{
    [Fact]
    public void AtEntry_TwoStrokesAreAlreadyDrawn()
    {
        var frame = new HighScoreFrameAnimation();

        Assert.Equal(1, frame.GetDrawnStroke());
        Assert.Equal(-1, frame.GetErasedStroke());
        Assert.Equal(HighScoreTableLayout.GetFrameStroke(1),
            HighScoreTableLayout.GetFrameStroke(frame.GetDrawnStroke()));
        Assert.False(frame.IsFinished());
    }

    [Fact]
    public void TheErasePass_StopsLeavingTheEightStrokeBandAndStaysThere()
    {
        var frame = new HighScoreFrameAnimation();
        while (!frame.IsFinished())
            frame.Tick();

        Assert.Equal(HighScoreTableLayout.FrameLastStroke, frame.GetDrawnStroke());
        Assert.Equal(HighScoreTableLayout.FrameEraseLastStroke, frame.GetErasedStroke());

        for (var tick = 0; tick < 100; tick++)
            frame.Tick();

        Assert.Equal(HighScoreTableLayout.FrameLastStroke, frame.GetDrawnStroke());
        Assert.Equal(HighScoreTableLayout.FrameEraseLastStroke, frame.GetErasedStroke());
    }

    [Fact]
    public void TheExpandAndErasePasses_TakeAboutASecond()
    {
        // 57 growing strokes + 49 erase strokes at two a fiftieth of a second = 53 fiftieths of a second
        // = 1.06 s — which at 6/5 of a tick each is about 64 port ticks.
        var frame = new HighScoreFrameAnimation();

        var ticks = 0;
        while (!frame.IsFinished())
        {
            frame.Tick();
            ticks++;
            Assert.True(ticks < 500, "the frame never finished");
        }

        Assert.InRange(ticks, 58, 72);
    }

    [Fact]
    public void TheVisibleBand_IsEightStrokesOfEightDifferentPaletteIndices()
    {
        // MARQ's flavour walks down by $11 a stroke, so the eight strokes the erase pass
        // leaves behind are palette indices 8…1 — the eight simultaneously cycling colours seen
        // on the cabinet.
        var frame = new HighScoreFrameAnimation();
        while (!frame.IsFinished())
            frame.Tick();

        var paletteIndices = new int[frame.GetDrawnStroke() - frame.GetErasedStroke()];
        for (var stroke = frame.GetErasedStroke() + 1; stroke <= frame.GetDrawnStroke(); stroke++)
            paletteIndices[stroke - frame.GetErasedStroke() - 1] = HighScoreTableLayout.GetFrameStrokePaletteIndex(stroke);

        Assert.Equal(new[] { 8, 7, 6, 5, 4, 3, 2, 1 }, paletteIndices);

        // …and the walk repeats, so the whole page's outer edge came back to $11's palette index.
        Assert.Equal(1, HighScoreTableLayout.GetFrameStrokePaletteIndex(HighScoreTableLayout.FrameLastStroke));
        Assert.Equal(8, HighScoreTableLayout.GetFrameStrokePaletteIndex(HighScoreTableLayout.FrameLastStroke - 7));
    }

    [Fact]
    public void TwoStrokesAreDrawnPerArcadeFrame()
    {
        var frame = new HighScoreFrameAnimation();

        // A fiftieth of a second is 6/5 of a port tick, so the first pair lands on tick 2 — and
        // never more than two strokes a tick, which is what the ROM's `LDA #2` counter
        // and its one-frame `NAP` add up to.
        frame.Tick();
        Assert.Equal(1, frame.GetDrawnStroke()); // 5 clock units — not a frame yet

        frame.Tick();
        Assert.Equal(3, frame.GetDrawnStroke()); // two strokes

        frame.Tick();
        frame.Tick();
        frame.Tick();
        Assert.Equal(9, frame.GetDrawnStroke()); // six strokes
    }
}
