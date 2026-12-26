using Robotron2084.Core;
using Robotron2084.Palette;
using Robotron2084.States.Attract.Models;

namespace Robotron2084.States.Attract;

/// <summary>
///     RRTABLE's <c>PRJNK</c> — the page PRINTS itself, and that order is what the arcade's
///     high score screen looks like when it appears (notes §98.6):
///     <list type="number">
///         <item>
///             <c>MAKP LOOPP</c> then <c>JSR FRAMER</c>: the wall is drawn on an EMPTY page
///             (the screen was cleared by <c>SCRCLR</c> before <c>TABORG</c>), so nothing else is on
///             screen until the frame's two passes have finished;
///         </item>
///         <item>
///             <c>PRJNK</c> prints TODAY'S list, FOUR ROWS A ARCADE FRAME (<c>TOD44</c>'s
///             <c>LDA #4 / STA PD+17,U</c> with a <c>NAP 1</c> per group — the first group prints at
///             once, and the last group of a list does not sleep);
///         </item>
///         <item>
///             then the top "GOD" entry (printed by <c>TABLE</c> itself, no sleep), the
///             ALL-TIME list (again four rows a frame) and finally the headers
///             (<c>LDA #SCRMES / JSR WRD7V</c>), which is why they are the LAST thing to
///             appear;
///         </item>
///         <item>
///             only then does <c>TABLE</c> start the four ramp processes
///             (<c>MAKP DECAZ/COLA/COLC/COLD</c>) and begin its 600-frame hold.
///         </item>
///     </list>
///     The printed rows are already in palette indices 9/10, and those palette indices are BLACK until
///     the ramps start (FRAMER zeroed the palette), so the text is drawn invisibly for the
///     few frames it takes to print and then comes up dark red as DECAZ/COLA write their
///     first byte — see <see cref="HighScorePalette" />.
/// </summary>
public sealed class HighScorePrintSequence
{
    /// <summary>
    ///     The ROM's <c>LDA #4</c>: four entries per sleep. It is added to <see cref="TodayRows" /> each time a group of
    ///     rows is printed.
    /// </summary>
    private const int RowsPerGroup = 4;

    private int _clockUnits;

    private HighScorePrintPhase _phase = HighScorePrintPhase.Waiting;

    /// <summary>All-time rows printed so far.</summary>
    public int AllTimeRows { get; private set; }

    /// <summary>True once the headers have been printed — the page is complete.</summary>
    public bool HeadersPrinted { get; private set; }

    /// <summary>Today's rows printed so far (0 until the frame has finished).</summary>
    public int TodayRows { get; private set; }

    /// <summary>True once the operator's top entry has been printed.</summary>
    public bool TopPrinted { get; private set; }

    /// <summary>True when the page has finished printing.</summary>
    public bool IsDone()
    {
        return _phase == HighScorePrintPhase.Done;
    }

    /// <summary>True while the page is still being printed (nothing is drawn before it starts).</summary>
    public bool IsPrinting()
    {
        return _phase is not (HighScorePrintPhase.Waiting or HighScorePrintPhase.Done);
    }

    /// <summary>
    ///     Advances the printing by one port tick. Nothing happens until
    ///     <paramref name="frameFinished" /> — the ROM's <c>JSR FRAMER</c> must return first.
    /// </summary>
    public void Tick(bool frameFinished, int todayCount, int allTimeCount)
    {
        if (_phase == HighScorePrintPhase.Waiting)
        {
            if (!frameFinished)
                return;

            // PRJNK's first group prints the moment it is called (TOD44 falls straight
            // into TOD33), so the first four rows appear with the frame's last stroke.
            _phase = HighScorePrintPhase.Today;
            Advance(todayCount, allTimeCount);
            return;
        }

        if (_phase == HighScorePrintPhase.Done)
            return;

        _clockUnits += ArcadeClock.UnitsPerPortTick;
        while (_clockUnits >= ArcadeClock.UnitsPerArcadeFrame)
        {
            _clockUnits -= ArcadeClock.UnitsPerArcadeFrame;
            Advance(todayCount, allTimeCount);
        }
    }

    /// <summary>Prints one group and walks the ROM's phase order on to the next.</summary>
    private void Advance(int todayCount, int allTimeCount)
    {
        while (true)
            switch (_phase)
            {
                case HighScorePrintPhase.Today:
                    TodayRows = Math.Min(todayCount, TodayRows + RowsPerGroup);
                    if (TodayRows < todayCount)
                        return;

                    _phase = HighScorePrintPhase.Top;
                    continue;

                case HighScorePrintPhase.Top:
                    // TABLE prints "( NAME ) SCORE" itself, between the two lists.
                    TopPrinted = true;
                    _phase = HighScorePrintPhase.AllTime;
                    continue;

                case HighScorePrintPhase.AllTime:
                    AllTimeRows = Math.Min(allTimeCount, AllTimeRows + RowsPerGroup);
                    if (AllTimeRows < allTimeCount)
                        return;

                    _phase = HighScorePrintPhase.Headers;
                    continue;

                case HighScorePrintPhase.Headers:
                    // SCRMES/WRD7V: the two "ROBOTRON HEROES" / "ALL TIME HEROES" lines
                    // are the very last thing the ROM prints on this page.
                    HeadersPrinted = true;
                    _phase = HighScorePrintPhase.Done;
                    return;

                default:
                    return;
            }
    }
}
